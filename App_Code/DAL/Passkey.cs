using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;

// Passkey (WebAuthn) sign-in: the member signs in with the fingerprint / face / PIN of their own phone or laptop.
// The server never sees a fingerprint: it keeps only the public key of the device (table tb_user_passkey,
// SQL/passkey_login.sql) and checks a signature over a one-time challenge.
// No NuGet package: the small parts needed (CBOR, COSE key, ES256 / RS256 signature check) are in this file.
public static class Passkey
{
    private const int ChallengeMinutes = 5;

    // ---------------- base64url ----------------

    public static string B64(byte[] b)
    {
        return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static byte[] FromB64(string s)
    {
        s = (s ?? "").Replace('-', '+').Replace('_', '/');

        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
            case 1: throw new FormatException("base64url");
        }

        return Convert.FromBase64String(s);
    }

    // ---------------- relying party (this site) ----------------

    // rpId is the site's domain from QRBaseUrl (also valid on its sub-domains); localhost is allowed for testing.
    public static bool GetRelyingParty(HttpRequest r, out string rpId, out string origin)
    {
        rpId = null;
        origin = null;

        string host = r.Url.Host.ToLowerInvariant();

        if (host == "localhost")
        {
            rpId = "localhost";
            origin = r.Url.GetLeftPart(UriPartial.Authority);
            return true;
        }

        string baseHost = "";

        try
        {
            baseHost = new Uri(ConfigurationManager.AppSettings["QRBaseUrl"] ?? "https://ksvj.org").Host.ToLowerInvariant();
        }
        catch
        {
        }

        if (baseHost.Length > 0 && (host == baseHost || host.EndsWith("." + baseHost)))
        {
            rpId = baseHost;
            origin = "https://" + host;      // passkeys only work on https
            return true;
        }

        return false;
    }

    // ---------------- one-time challenge (kept in the session) ----------------

    public static string NewChallenge(HttpContext ctx, string key)
    {
        var bytes = new byte[32];

        using (var rng = RandomNumberGenerator.Create())
            rng.GetBytes(bytes);

        string c = B64(bytes);
        ctx.Session[key] = c + "|" + DateTime.UtcNow.Ticks;

        return c;
    }

    // Returns the challenge once (then it is gone), or null if missing / expired
    private static string TakeChallenge(HttpContext ctx, string key)
    {
        string v = ctx.Session[key] as string;
        ctx.Session.Remove(key);

        if (string.IsNullOrEmpty(v))
            return null;

        string[] p = v.Split('|');
        long ticks;

        if (p.Length != 2 || !long.TryParse(p[1], out ticks) ||
            DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc) > TimeSpan.FromMinutes(ChallengeMinutes))
            return null;

        return p[0];
    }

    // ---------------- CBOR (just enough for WebAuthn) ----------------

    private static object CborRead(byte[] d, ref int p, int depth)
    {
        if (depth > 8 || p >= d.Length)
            throw new FormatException("cbor");

        byte ib = d[p++];
        int major = ib >> 5, ai = ib & 31;
        long val;

        if (ai < 24) val = ai;
        else if (ai == 24) val = d[p++];
        else if (ai == 25) { val = (d[p] << 8) | d[p + 1]; p += 2; }
        else if (ai == 26) { val = ((long)d[p] << 24) | ((long)d[p + 1] << 16) | ((long)d[p + 2] << 8) | d[p + 3]; p += 4; }
        else if (ai == 27) { val = 0; for (int i = 0; i < 8; i++) val = (val << 8) | d[p + i]; p += 8; }
        else throw new FormatException("cbor");

        switch (major)
        {
            case 0: return val;
            case 1: return -1 - val;
            case 2:
            {
                if (val < 0 || val > d.Length - p) throw new FormatException("cbor");
                var b = new byte[val];
                Buffer.BlockCopy(d, p, b, 0, (int)val);
                p += (int)val;
                return b;
            }
            case 3:
            {
                if (val < 0 || val > d.Length - p) throw new FormatException("cbor");
                string s = Encoding.UTF8.GetString(d, p, (int)val);
                p += (int)val;
                return s;
            }
            case 4:
            {
                if (val < 0 || val > d.Length) throw new FormatException("cbor");
                var l = new List<object>();
                for (long i = 0; i < val; i++) l.Add(CborRead(d, ref p, depth + 1));
                return l;
            }
            case 5:
            {
                if (val < 0 || val > d.Length) throw new FormatException("cbor");
                var m = new Dictionary<object, object>();
                for (long i = 0; i < val; i++)
                {
                    object k = CborRead(d, ref p, depth + 1);
                    m[k] = CborRead(d, ref p, depth + 1);
                }
                return m;
            }
            case 6: return CborRead(d, ref p, depth + 1);
            default: return null;     // true / false / null / floats: not needed
        }
    }

    private static Dictionary<object, object> CborMap(byte[] d, int start, out int end)
    {
        int p = start;
        var m = CborRead(d, ref p, 0) as Dictionary<object, object>;

        if (m == null)
            throw new FormatException("cbor map");

        end = p;
        return m;
    }

    // ---------------- COSE public key -> signature check ----------------

    // ES256 (-7) and RS256 (-257): what phones, Windows Hello and security keys use
    private static bool VerifySignature(byte[] cosePublicKey, byte[] data, byte[] signature)
    {
        int end;
        Dictionary<object, object> k = CborMap(cosePublicKey, 0, out end);
        long alg = Convert.ToInt64(k[(long)3]);

        if (alg == -7)
        {
            var prm = new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                Q = new ECPoint { X = (byte[])k[(long)-2], Y = (byte[])k[(long)-3] }
            };

            using (ECDsa ec = ECDsa.Create(prm))
                return ec.VerifyData(data, DerToP1363(signature, 32), HashAlgorithmName.SHA256);
        }

        if (alg == -257)
        {
            var prm = new RSAParameters { Modulus = (byte[])k[(long)-1], Exponent = (byte[])k[(long)-2] };

            using (RSA rsa = RSA.Create())
            {
                rsa.ImportParameters(prm);
                return rsa.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            }
        }

        throw new NotSupportedException("Unsupported key type.");
    }

    private static long CoseAlg(byte[] cose)
    {
        int end;
        return Convert.ToInt64(CborMap(cose, 0, out end)[(long)3]);
    }

    // ECDSA signatures arrive as DER (SEQUENCE of two INTEGERs); .NET wants r || s
    private static byte[] DerToP1363(byte[] der, int size)
    {
        int p = 0;

        if (der[p++] != 0x30) throw new FormatException("sig");

        int len = der[p++];
        if ((len & 0x80) != 0) p += len & 0x7f;

        if (der[p++] != 0x02) throw new FormatException("sig");
        int rl = der[p++];
        byte[] r = new byte[rl];
        Buffer.BlockCopy(der, p, r, 0, rl);
        p += rl;

        if (der[p++] != 0x02) throw new FormatException("sig");
        int sl = der[p++];
        byte[] s = new byte[sl];
        Buffer.BlockCopy(der, p, s, 0, sl);

        var o = new byte[size * 2];
        CopyRight(r, o, 0, size);
        CopyRight(s, o, size, size);
        return o;
    }

    private static void CopyRight(byte[] src, byte[] dst, int offset, int size)
    {
        int skip = 0;
        while (src.Length - skip > size && src[skip] == 0) skip++;

        int n = src.Length - skip;
        if (n > size) throw new FormatException("sig");

        Buffer.BlockCopy(src, skip, dst, offset + size - n, n);
    }

    // ---------------- client data / authenticator data ----------------

    private static void CheckClientData(byte[] clientData, string type, string challenge, string origin)
    {
        var json = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(clientData));

        if (Convert.ToString(json["type"]) != type)
            throw new Exception("Wrong request type.");

        if (!SameText(Convert.ToString(json["challenge"]), challenge))
            throw new Exception("The sign-in request has expired. Please try again.");

        if (Convert.ToString(json["origin"]) != origin)
            throw new Exception("Wrong site.");

        if (json.ContainsKey("crossOrigin") && json["crossOrigin"] is bool && (bool)json["crossOrigin"])
            throw new Exception("Cross-origin request refused.");
    }

    private static bool SameText(string a, string b)
    {
        if (a == null || b == null || a.Length != b.Length)
            return false;

        int diff = 0;
        for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
        return diff == 0;
    }

    // rpIdHash(32) flags(1) signCount(4) ...; user presence and user verification (fingerprint / PIN) are both required
    private static void CheckAuthData(byte[] ad, string rpId, bool needAttested, out uint signCount)
    {
        if (ad == null || ad.Length < 37)
            throw new FormatException("authData");

        byte[] expected;
        using (var sha = SHA256.Create())
            expected = sha.ComputeHash(Encoding.UTF8.GetBytes(rpId));

        for (int i = 0; i < 32; i++)
            if (ad[i] != expected[i])
                throw new Exception("Wrong site.");

        byte flags = ad[32];

        if ((flags & 0x01) == 0 || (flags & 0x04) == 0)
            throw new Exception("Fingerprint / screen lock check was not done on the device.");

        if (needAttested && (flags & 0x40) == 0)
            throw new Exception("No key was created.");

        signCount = ((uint)ad[33] << 24) | ((uint)ad[34] << 16) | ((uint)ad[35] << 8) | ad[36];
    }

    // ---------------- registration (the member is signed in) ----------------

    // Returns null when saved, otherwise the reason
    public static string VerifyRegistration(HttpContext ctx, int userId, string clientDataB64, string attestationB64, string deviceName)
    {
        try
        {
            string rpId, origin;

            if (!GetRelyingParty(ctx.Request, out rpId, out origin))
                return "Fingerprint login is only available on the official site address.";

            string challenge = TakeChallenge(ctx, "pk_reg");

            if (challenge == null)
                return "The request has expired. Please try again.";

            byte[] clientData = FromB64(clientDataB64);
            CheckClientData(clientData, "webauthn.create", challenge, origin);

            byte[] att = FromB64(attestationB64);
            int end;
            Dictionary<object, object> a = CborMap(att, 0, out end);
            byte[] ad = a["authData"] as byte[];

            uint signCount;
            CheckAuthData(ad, rpId, true, out signCount);

            // attested credential data: aaguid(16) idLen(2) id key...
            if (ad.Length < 55) throw new FormatException("authData");

            int idLen = (ad[53] << 8) | ad[54];
            if (idLen < 16 || idLen > 1023 || ad.Length < 55 + idLen) throw new FormatException("credential id");

            var credId = new byte[idLen];
            Buffer.BlockCopy(ad, 55, credId, 0, idLen);

            int keyStart = 55 + idLen, keyEnd;
            CborMap(ad, keyStart, out keyEnd);

            var cose = new byte[keyEnd - keyStart];
            Buffer.BlockCopy(ad, keyStart, cose, 0, cose.Length);

            long alg = CoseAlg(cose);

            if (alg != -7 && alg != -257)
                return "This device uses a key type that is not supported.";

            var ht = new Hashtable();
            ht["@UserId"] = userId;
            ht["@CredId"] = B64(credId);
            ht["@Key"] = cose;
            ht["@Alg"] = (int)alg;
            ht["@Count"] = (long)signCount;
            ht["@Name"] = string.IsNullOrWhiteSpace(deviceName) ? "My device" : (deviceName.Trim().Length > 100 ? deviceName.Trim().Substring(0, 100) : deviceName.Trim());

            var db = new cls_Database();

            try
            {
                if (!db.Execute(
                    "INSERT INTO dbo.tb_user_passkey (UserId, CredentialId, PublicKey, Alg, SignCount, DeviceName) " +
                    "VALUES (@UserId, @CredId, @Key, @Alg, @Count, @Name)", ht))
                    return "Could not save the passkey. " + db.ErrMessage;
            }
            finally
            {
                db.CloseDatabase();
            }

            return null;
        }
        catch (Exception ex)
        {
            return ex is FormatException || ex is IndexOutOfRangeException || ex is KeyNotFoundException || ex is InvalidCastException
                ? "The device sent an unreadable answer."
                : ex.Message;
        }
    }

    // ---------------- sign-in (nobody is signed in yet) ----------------

    // Returns the UserId (> 0) when the signature is good, otherwise 0 and the reason in error
    public static int VerifyAssertion(HttpContext ctx, string credIdB64, string clientDataB64, string authDataB64, string signatureB64, out string error)
    {
        error = "Fingerprint sign-in failed.";

        try
        {
            string rpId, origin;

            if (!GetRelyingParty(ctx.Request, out rpId, out origin))
            {
                error = "Fingerprint login is only available on the official site address.";
                return 0;
            }

            string challenge = TakeChallenge(ctx, "pk_auth");

            if (challenge == null)
            {
                error = "The sign-in request has expired. Please try again.";
                return 0;
            }

            // the passkey that was used
            string credId = B64(FromB64(credIdB64));       // normalise
            var ht = new Hashtable();
            ht["@Id"] = credId;

            DataRow row = null;
            var db = new cls_Database();

            try
            {
                var ds = new DataSet();

                if (db.GetDataSet(ref ds, "SELECT PasskeyId, UserId, PublicKey, SignCount FROM dbo.tb_user_passkey WHERE CredentialId = @Id AND Del = 0", ht) &&
                    ds.Tables.Count > 0 && ds.Tables[0].Rows.Count == 1)
                    row = ds.Tables[0].Rows[0];
            }
            finally
            {
                db.CloseDatabase();
            }

            if (row == null)
            {
                error = "This device is not registered. Sign in with your CNIC and password, then enable fingerprint login.";
                return 0;
            }

            byte[] clientData = FromB64(clientDataB64);
            CheckClientData(clientData, "webauthn.get", challenge, origin);

            byte[] ad = FromB64(authDataB64);
            uint signCount;
            CheckAuthData(ad, rpId, false, out signCount);

            byte[] signed;
            using (var sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(clientData);
                signed = new byte[ad.Length + h.Length];
                Buffer.BlockCopy(ad, 0, signed, 0, ad.Length);
                Buffer.BlockCopy(h, 0, signed, ad.Length, h.Length);
            }

            if (!VerifySignature((byte[])row["PublicKey"], signed, FromB64(signatureB64)))
            {
                error = "The fingerprint could not be verified.";
                return 0;
            }

            // a counter that goes backwards means the key was copied
            long stored = Convert.ToInt64(row["SignCount"]);

            if ((signCount != 0 || stored != 0) && signCount <= stored)
            {
                error = "This passkey looks copied and was refused. Please contact the office.";
                return 0;
            }

            var up = new Hashtable();
            up["@Id"] = Convert.ToInt32(row["PasskeyId"]);
            up["@Count"] = (long)signCount;

            var db2 = new cls_Database();

            try
            {
                db2.Execute("UPDATE dbo.tb_user_passkey SET SignCount = @Count, LastUsedOn = GETDATE() WHERE PasskeyId = @Id", up);
            }
            finally
            {
                db2.CloseDatabase();
            }

            return Convert.ToInt32(row["UserId"]);
        }
        catch (Exception ex)
        {
            error = ex is FormatException || ex is IndexOutOfRangeException || ex is KeyNotFoundException || ex is InvalidCastException || ex is NotSupportedException
                ? "The device sent an unreadable answer."
                : ex.Message;
            return 0;
        }
    }

    // ---------------- the member's devices ----------------

    public static DataTable List(int userId)
    {
        var ht = new Hashtable();
        ht["@UserId"] = userId;

        var db = new cls_Database();

        try
        {
            var ds = new DataSet();

            if (db.GetDataSet(ref ds,
                "SELECT PasskeyId, DeviceName, CreatedOn, LastUsedOn FROM dbo.tb_user_passkey " +
                "WHERE UserId = @UserId AND Del = 0 ORDER BY CreatedOn DESC", ht) && ds.Tables.Count > 0)
                return ds.Tables[0];

            return null;
        }
        finally
        {
            db.CloseDatabase();
        }
    }

    // Staff view: every registered device with its owner (to remove the device of a member who lost a phone)
    public static DataTable ListAll()
    {
        var db = new cls_Database();

        try
        {
            var ds = new DataSet();

            if (db.GetDataSet(ref ds,
                "SELECT p.PasskeyId, p.DeviceName, p.CreatedOn, p.LastUsedOn, u.UserName, u.FullName, u.MemberShipNo " +
                "FROM dbo.tb_user_passkey p JOIN dbo.User_mst u ON u.UserId = p.UserId " +
                "WHERE p.Del = 0 ORDER BY u.FullName, p.CreatedOn DESC") && ds.Tables.Count > 0)
                return ds.Tables[0];

            return null;
        }
        finally
        {
            db.CloseDatabase();
        }
    }

    public static bool RemoveAny(int passkeyId)
    {
        var ht = new Hashtable();
        ht["@Id"] = passkeyId;

        var db = new cls_Database();

        try
        {
            return db.Execute("UPDATE dbo.tb_user_passkey SET Del = 1 WHERE PasskeyId = @Id", ht);
        }
        finally
        {
            db.CloseDatabase();
        }
    }

    // credential ids already registered (so the same device is not added twice)
    public static List<string> CredentialIds(int userId)
    {
        var list = new List<string>();
        var ht = new Hashtable();
        ht["@UserId"] = userId;

        var db = new cls_Database();

        try
        {
            var ds = new DataSet();

            if (db.GetDataSet(ref ds, "SELECT CredentialId FROM dbo.tb_user_passkey WHERE UserId = @UserId AND Del = 0", ht) && ds.Tables.Count > 0)
                foreach (DataRow r in ds.Tables[0].Rows)
                    list.Add(Convert.ToString(r[0]));
        }
        finally
        {
            db.CloseDatabase();
        }

        return list;
    }

    public static bool Remove(int userId, int passkeyId)
    {
        var ht = new Hashtable();
        ht["@UserId"] = userId;
        ht["@Id"] = passkeyId;

        var db = new cls_Database();

        try
        {
            return db.Execute("UPDATE dbo.tb_user_passkey SET Del = 1 WHERE PasskeyId = @Id AND UserId = @UserId", ht);
        }
        finally
        {
            db.CloseDatabase();
        }
    }

    // ---------------- session (same values as the password login) ----------------

    public static bool SignIn(HttpContext ctx, int userId, out string error)
    {
        error = "Unable to sign in.";

        var u = new cls_Users();

        if (!u.CheckLoginByUserId(userId))
        {
            error = "This account cannot sign in (inactive or no role).";
            return false;
        }

        string signedInAt;
        if (!clsSignIns.CanSignIn(ctx, userId, out signedInAt))
        {
            error = clsSignIns.BlockedMessage(signedInAt);
            return false;
        }

        ctx.Session["UserId"] = u.UserId;
        ctx.Session["UserName"] = u.UserName;
        ctx.Session["AdminName"] = u.FullName;
        ctx.Session["RoleId"] = u.RoleId;
        ctx.Session["CompanyId"] = u.CompanyId;
        ctx.Session["UserEmailId"] = u.Email;
        FiscalYearSession.Apply(ctx.Session, u.CompanyId);     // working year = the active fiscal year
        ctx.Session["IsAdmin"] = u.IsAdmin;
        ctx.Session["MemberId"] = u.MemberId;
        ctx.Session["MemberShipNo"] = u.MemberShipNo;
        ctx.Session["CNICNo"] = u.CNICNo;
        ctx.Session["Gender"] = u.Gender;
        ctx.Session["ImagePath"] = u.ImagePath;
        // No password typed here, so only the stored flag counts (weak password seen at an earlier sign-in,
        // or a password reset by an administrator): the change cannot be skipped with the fingerprint.
        ctx.Session[PasswordPolicy.SessionKey] = PasswordPolicy.GetStoredFlag(u.UserId);

        System.Web.Security.FormsAuthentication.SetAuthCookie(u.UserName, false);
        return true;
    }
}
