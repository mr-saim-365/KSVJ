// Passkey (fingerprint / face / screen lock) sign-in and "add this device".
// Talks to /Passkey.ashx. The fingerprint itself never leaves the device.
(function () {
    'use strict';

    var url = function (action) {
        return (window.PASSKEY_URL || 'Passkey.ashx') + '?a=' + action;
    };

    var b64u = function (buf) {
        var s = '', b = new Uint8Array(buf);
        for (var i = 0; i < b.length; i++) s += String.fromCharCode(b[i]);
        return btoa(s).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
    };

    var fromB64u = function (s) {
        s = s.replace(/-/g, '+').replace(/_/g, '/');
        while (s.length % 4) s += '=';
        var bin = atob(s), b = new Uint8Array(bin.length);
        for (var i = 0; i < bin.length; i++) b[i] = bin.charCodeAt(i);
        return b.buffer;
    };

    var post = function (action, body) {
        return fetch(url(action), {
            method: 'POST',
            credentials: 'same-origin',
            headers: { 'Content-Type': 'application/json', 'X-Passkey': '1' },
            body: JSON.stringify(body || {})
        }).then(function (r) {
            return r.json().catch(function () { return { ok: false, error: 'Unexpected answer from the server.' }; });
        });
    };

    var supported = function () {
        return !!(window.PublicKeyCredential && navigator.credentials && navigator.credentials.get && window.isSecureContext);
    };

    var friendly = function (e) {
        if (e && (e.name === 'NotAllowedError' || e.name === 'AbortError')) return 'Fingerprint sign-in was cancelled or no fingerprint is registered on this device. Please sign in with your password first, then open Fingerprint Login on the dashboard to register it.';
        if (e && e.name === 'InvalidStateError') return 'This device is already added.';
        return (e && e.message) || 'Fingerprint login failed.';
    };

    // Sign in: the device lists the passkeys of this site, the member touches the sensor
    var login = function () {
        return post('auth-options').then(function (o) {
            if (!o.ok) throw new Error(o.error);

            return navigator.credentials.get({
                publicKey: {
                    challenge: fromB64u(o.challenge),
                    rpId: o.rpId,
                    timeout: o.timeout,
                    userVerification: o.userVerification
                }
            });
        }).then(function (c) {
            return post('auth-verify', {
                id: c.id,
                clientDataJSON: b64u(c.response.clientDataJSON),
                authenticatorData: b64u(c.response.authenticatorData),
                signature: b64u(c.response.signature)
            });
        }).then(function (r) {
            if (!r.ok) throw new Error(r.error);
            try { localStorage.setItem('ksvjPasskey', '1'); } catch (x) { }
            window.location.href = r.redirect;
        });
    };

    // Add this device to the signed-in account
    var register = function (deviceName) {
        return post('reg-options').then(function (o) {
            if (!o.ok) throw new Error(o.error);

            o.challenge = fromB64u(o.challenge);
            o.user.id = fromB64u(o.user.id);
            (o.excludeCredentials || []).forEach(function (c) { c.id = fromB64u(c.id); });
            delete o.ok;

            return navigator.credentials.create({ publicKey: o });
        }).then(function (c) {
            return post('reg-verify', {
                clientDataJSON: b64u(c.response.clientDataJSON),
                attestationObject: b64u(c.response.attestationObject),
                deviceName: deviceName || ''
            });
        }).then(function (r) {
            if (!r.ok) throw new Error(r.error);
            try { localStorage.setItem('ksvjPasskey', '1'); } catch (x) { }
        });
    };

    // true once this browser has registered or used a fingerprint login
    var known = function () {
        try { return localStorage.getItem('ksvjPasskey') === '1'; } catch (x) { return true; }
    };

    window.KsvjPasskey = { supported: supported, known: known, login: login, register: register, friendly: friendly };
})();
