function base64UrlToBytes(base64Url) {
    let base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
    while (base64.length % 4) { base64 += '='; }
    return Uint8Array.from(atob(base64), c => c.charCodeAt(0));
}

function bytesToBase64Url(buffer) {
    let binary = '';
    let bytes = new Uint8Array(buffer);
    for (let i = 0; i < bytes.byteLength; i++) {
        binary += String.fromCharCode(bytes[i]);
    }
    return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=/g, '');
}

window.passkeyInterop = {
    register: async function (optionsObj) {
        // Map standard text properties to browser binary memory structures
        optionsObj.publicKey.challenge = base64UrlToBytes(optionsObj.publicKey.challenge);
        optionsObj.publicKey.user.id = base64UrlToBytes(optionsObj.publicKey.user.id);
        
        if (optionsObj.publicKey.excludeCredentials) {
            optionsObj.publicKey.excludeCredentials.forEach(c => c.id = base64UrlToBytes(c.id));
        }

        // Trigger the physical device biometric prompt (Windows Hello / Apple TouchID)
        const credential = await navigator.credentials.create({ publicKey: optionsObj.publicKey });

        // Map binary device outputs back to safe transport strings
        return {
            id: credential.id,
            rawId: bytesToBase64Url(credential.rawId),
            type: credential.type,
            response: {
                clientDataJSON: bytesToBase64Url(credential.response.clientDataJSON),
                attestationObject: bytesToBase64Url(credential.response.attestationObject)
            }
        };
    }
};
