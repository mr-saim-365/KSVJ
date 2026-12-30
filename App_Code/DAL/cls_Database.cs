// ════════════════════════════════════════════════════════════════
//  cls_Database.cs  —  App_Code/cls_Database.cs
//
//  Exact C# conversion of your VB.NET cls_Database class.
//  Reads the SAME Web.config keys:
//      app_Server | app_Database | app_UserName | app_password
//
//  For (localdb)\MSSQLLocalDB  → leave UserName/password blank
//                              → uses Integrated Security
//  For SQL Server with SQL Auth → fill both in Web.config
// ════════════════════════════════════════════════════════════════
using System;
using System.Collections;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Xml;

public class cls_Database
{
    // ── Private fields ────────────────────────────────────────────
    private string        _server;
    private string        _database;
    private string        _userName;
    private string        _password;
    private SqlConnection _connection;
    private SqlCommand    _command;
    private string        _connectionString;

    public string ErrMessage { get; set; }

    internal string ConnectionString => _connectionString;

    /// <summary>A new, unopened connection, for code that runs its own transaction.</summary>
    protected SqlConnection NewConnection() { return new SqlConnection(BuildConnectionString()); }

    // ════════════════════════════════════════════════════════════════
    //  BuildConnectionString
    //  Blank UserName = localdb = Integrated Security (Windows Auth)
    // ════════════════════════════════════════════════════════════════
    private string BuildConnectionString()
    {
        _server   = ConfigurationManager.AppSettings["app_Server"]   ?? "";
        _database = ConfigurationManager.AppSettings["app_Database"] ?? "";
        _userName = ConfigurationManager.AppSettings["app_UserName"] ?? "";
        _password = ConfigurationManager.AppSettings["app_password"] ?? "";

        if (string.IsNullOrWhiteSpace(_userName))
            return $"server={_server};database={_database};" +
                   "Integrated Security=True;" +
                   "Connect Timeout=1000;TrustServerCertificate=True";

        return $"server={_server};database={_database};" +
               $"uid={_userName};password={_password};" +
               "Connect Timeout=1000;TrustServerCertificate=True";
    }

    // ════════════════════════════════════════════════════════════════
    //  OpenDatabase — exact match of your VB OpenDatabase()
    // ════════════════════════════════════════════════════════════════
    public bool OpenDatabase()
    {
        try
        {
            if (_connection != null)
            {
                if (_connection.State == ConnectionState.Open)
                    return true;

                _connection = new SqlConnection(BuildConnectionString());
                _connection.Open();
                _connectionString = _connection.ConnectionString;
                return true;
            }
            else
            {
                _connection = new SqlConnection(BuildConnectionString());
                _connection.Open();
                _connectionString = _connection.ConnectionString;
                return true;
            }
        }
        catch (SqlException ex) { ErrMessage = ex.Message; return false; }
        catch (Exception ex)    { ErrMessage = ex.Message; return false; }
    }

    // ════════════════════════════════════════════════════════════════
    //  CloseDatabase
    // ════════════════════════════════════════════════════════════════
    public bool CloseDatabase()
    {
        try
        {
            _connection?.Close();
            _connection = null;
            return true;
        }
        catch (SqlException ex) { ErrMessage = ex.Message; return false; }
        catch (Exception ex)    { ErrMessage = ex.Message; return false; }
    }

    // ════════════════════════════════════════════════════════════════
    //  GetData — with Hashtable parameters
    // ════════════════════════════════════════════════════════════════
    public bool GetData(ref SqlDataReader rs, string sql, Hashtable htImage)
    {
        try
        {
            if (!OpenDatabase()) return false;
            _command = new SqlCommand(sql, _connection);
            foreach (DictionaryEntry entry in htImage)
                _command.Parameters.Add(
                    new SqlParameter(entry.Key.ToString(), entry.Value));
            rs = _command.ExecuteReader();
            return true;
        }
        catch (SqlException ex) { ErrMessage = ex.Message; return false; }
        catch (Exception ex)    { ErrMessage = ex.Message; return false; }
    }

    // ════════════════════════════════════════════════════════════════
    //  GetData — plain SQL
    // ════════════════════════════════════════════════════════════════
    public bool GetData(ref SqlDataReader rs, string sql)
    {
        try
        {
            if (!OpenDatabase()) return false;
            _command = new SqlCommand(sql, _connection);
            rs = _command.ExecuteReader();
            return true;
        }
        catch (SqlException ex) { ErrMessage = ex.Message; return false; }
        catch (Exception ex)    { ErrMessage = ex.Message; return false; }
    }

    // ════════════════════════════════════════════════════════════════
    //  GetXmlData
    // ════════════════════════════════════════════════════════════════
    public bool GetXmlData(ref XmlReader rs, string sql)
    {
        try
        {
            if (!OpenDatabase()) return false;
            _command = new SqlCommand(sql, _connection);
            rs = _command.ExecuteXmlReader();
            return true;
        }
        catch (SqlException ex) { ErrMessage = ex.Message; return false; }
        catch (Exception ex)    { ErrMessage = ex.Message; return false; }
    }

    // ════════════════════════════════════════════════════════════════
    //  Execute — with Hashtable parameters
    // ════════════════════════════════════════════════════════════════
    public bool Execute(string sql, Hashtable htImage)
    {
        try
        {
            if (!OpenDatabase()) return false;
            _command = new SqlCommand(sql, _connection);
            foreach (DictionaryEntry entry in htImage)
                _command.Parameters.Add(
                    new SqlParameter(entry.Key.ToString(), entry.Value));
            _command.ExecuteNonQuery();
            return true;
        }
        catch (SqlException ex) { ErrMessage = ex.Message; return false; }
        catch (Exception ex)    { ErrMessage = ex.Message; return false; }
    }

    // ════════════════════════════════════════════════════════════════
    //  Execute — plain SQL
    // ════════════════════════════════════════════════════════════════
    public bool Execute(string sql)
    {
        try
        {
            if (!OpenDatabase()) return false;
            _command = new SqlCommand(sql, _connection);
            _command.ExecuteNonQuery();
            return true;
        }
        catch (SqlException ex) { ErrMessage = ex.Message; return false; }
        catch (Exception ex)    { ErrMessage = ex.Message; return false; }
    }

    // ════════════════════════════════════════════════════════════════
    //  GetDataTable
    // ════════════════════════════════════════════════════════════════
    public bool GetDataTable(ref DataTable ds, string sql)
    {
        try
        {
            if (!OpenDatabase()) return false;
            ds = new DataTable();
            new SqlDataAdapter(sql, _connection).Fill(ds);
            return true;
        }
        catch (SqlException ex) { ErrMessage = ex.Message; return false; }
        catch (Exception ex)    { ErrMessage = ex.Message; return false; }
    }

    // ════════════════════════════════════════════════════════════════
    //  GetDataSet — plain SQL
    // ════════════════════════════════════════════════════════════════
    public bool GetDataSet(ref DataSet ds, string sql)
    {
        try
        {
            if (!OpenDatabase()) return false;
            ds = new DataSet();
            new SqlDataAdapter(sql, _connection).Fill(ds);
            return true;
        }
        catch (SqlException ex) { ErrMessage = ex.Message; return false; }
        catch (Exception ex)    { ErrMessage = ex.Message; return false; }
    }

    // ════════════════════════════════════════════════════════════════
    //  GetDataSet — with Hashtable parameters
    // ════════════════════════════════════════════════════════════════
    public bool GetDataSet(ref DataSet ds, string sql, Hashtable htImage)
    {
        try
        {
            if (!OpenDatabase()) return false;
            ds      = new DataSet();
            _command = new SqlCommand(sql, _connection);
            foreach (DictionaryEntry entry in htImage)
                _command.Parameters.Add(
                    new SqlParameter(entry.Key.ToString(), entry.Value));
            new SqlDataAdapter(_command).Fill(ds);
            return true;
        }
        catch (SqlException ex) { ErrMessage = ex.Message; return false; }
        catch (Exception ex)    { ErrMessage = ex.Message; return false; }
    }

    // ════════════════════════════════════════════════════════════════
    //  ExecuteStoredProcedure — with SqlParameter array
    // ════════════════════════════════════════════════════════════════
    public bool ExecuteStoredProcedure(string spName,
                                        SqlParameter[] parameters,
                                        ref SqlDataReader rs)
    {
        try
        {
            if (!OpenDatabase()) return false;
            _command = new SqlCommand(spName, _connection)
            {
                CommandType    = CommandType.StoredProcedure,
                CommandTimeout = 120
            };
            for (int i = 0; i < parameters.Length; i++)
            {
                var p = _command.CreateParameter();
                p.ParameterName = parameters[i].ParameterName;
                p.SqlDbType     = parameters[i].SqlDbType;
                p.Direction     = parameters[i].Direction;
                p.Size          = parameters[i].Size;
                p.Value         = parameters[i].Value;
                _command.Parameters.Add(p);
            }
            rs = _command.ExecuteReader();
            return true;
        }
        catch (SqlException ex) { ErrMessage = ex.Message; return false; }
        catch (Exception ex)    { ErrMessage = ex.Message; return false; }
    }

    // ════════════════════════════════════════════════════════════════
    //  Encrypt / Decrypt — XOR 13
    //  EXACT match of your VB Encrypt() / Decrypt() functions
    //  Both functions are identical (XOR is self-reversing)
    // ════════════════════════════════════════════════════════════════
    public static string Encrypt(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        char[] chars = input.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            chars[i] = (char)(chars[i] ^ 13);
        return new string(chars);
    }

    public static string Decrypt(string input) => Encrypt(input); // XOR is self-reversing
}
