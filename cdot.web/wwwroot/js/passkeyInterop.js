// 1. Core Cryptographic Helper Functions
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

// Inside your wwwroot/js/passkeyInterop.js file

// 🌟 THE UTILITY CURE: Translates standard base64 strings into pristine Base64Url formatting!
function toBase64Url(base64String) {
    return base64String
        .replace(/\+/g, '-') // Swap plus signs out for hyphens
        .replace(/\//g, '_') // Swap forward slashes out for underscores
        .replace(/=/g, '');  // Strip out standard trailer padding symbols entirely
}

async function initiatePasskeyLogin(buttonElement) {
    try {
        buttonElement.disabled = true;
        
        const emailInput = document.querySelector('input[type="email"]');
        if (!emailInput || !emailInput.value) {
            alert("Please enter your email address first.");
            buttonElement.disabled = false;
            return;
        }

        // Fetch options mapping parameters via string template query filters
        const optionsResponse = await fetch(`/api/auth/passkey-login-options?email=${encodeURIComponent(emailInput.value)}`, { method: 'POST' });
        if (!optionsResponse.ok) throw new Error("Failed to load credential challenge criteria from server.");
        
        const options = await optionsResponse.json();

        // Reconstitute incoming challenge buffers safely
        options.challenge = Uint8Array.from(atob(options.challenge.replace(/-/g, '+').replace(/_/g, '/')), c => c.charCodeAt(0));
        if (options.allowCredentials) {
            options.allowCredentials.forEach(c => {
                c.id = Uint8Array.from(atob(c.id.replace(/-/g, '+').replace(/_/g, '/')), c => c.charCodeAt(0));
            });
        }

        // Trigger native biometric dialog selection window popup pass
        const assertion = await navigator.credentials.get({ publicKey: options });

        // 🌟 FIXED: Map the binary arrays to the precise cryptographic Base64Url parameters the backend requires!
        const assertionPayload = {
            id: toBase64Url(assertion.id),
            rawId: toBase64Url(btoa(String.fromCharCode.apply(null, new Uint8Array(assertion.rawId)))),
            type: assertion.type,
            response: {
                authenticatorData: toBase64Url(btoa(String.fromCharCode.apply(null, new Uint8Array(assertion.response.authenticatorData)))),
                clientDataJSON: toBase64Url(btoa(String.fromCharCode.apply(null, new Uint8Array(assertion.response.clientDataJSON)))),
                signature: toBase64Url(btoa(String.fromCharCode.apply(null, new Uint8Array(assertion.response.signature)))),
                userHandle: assertion.response.userHandle ? toBase64Url(btoa(String.fromCharCode.apply(null, new Uint8Array(assertion.response.userHandle)))) : null
            }
        };

        // Package and submit the form parameters payload statelessly over HTTP POST
        const formData = new FormData();
        formData.append("assertionJsonPayload", JSON.stringify(assertionPayload));
        formData.append("loginChallenge", btoa(String.fromCharCode.apply(null, options.challenge)));

        const submitResponse = await fetch('/api/auth/passkey-login-form-post', {
            method: 'POST',
            body: formData
        });

        if (submitResponse.redirected) {
            window.location.href = submitResponse.url;
        } else {
            const errorData = await submitResponse.json();
            alert("Passkey match failed: " + (errorData.error || "Verification mismatch."));
            buttonElement.disabled = false;
        }

    } catch (error) {
        console.error("Passkey Execution Intercept Error:", error);
        alert("Authentication failed: " + error.message);
        buttonElement.disabled = false;
    }
}

// 2. Main Interop Handshake Methods Object Definition
window.passkeyInterop = {
    register: async function (optionsObj) {
        if (typeof optionsObj === 'string') optionsObj = JSON.parse(optionsObj);
        if (optionsObj.publicKey === undefined && optionsObj.challenge !== undefined) {
            optionsObj = { publicKey: optionsObj };
        }

        optionsObj.publicKey.challenge = base64UrlToBytes(optionsObj.publicKey.challenge);
        optionsObj.publicKey.user.id = base64UrlToBytes(optionsObj.publicKey.user.id);
        
        if (optionsObj.publicKey.excludeCredentials) {
            optionsObj.publicKey.excludeCredentials.forEach(c => {
                c.id = base64UrlToBytes(c.id);
            });
        }

        const credential = await navigator.credentials.create({ publicKey: optionsObj.publicKey });

        return {
            id: credential.id,
            rawId: bytesToBase64Url(credential.rawId),
            type: credential.type,
            response: {
                clientDataJSON: bytesToBase64Url(credential.response.clientDataJSON),
                attestationObject: bytesToBase64Url(credential.response.attestationObject)
            }
        };
    }, // 👈 A clean comma separating register from login

    login: async function (optionsObj) {
        if (typeof optionsObj === 'string') optionsObj = JSON.parse(optionsObj);
        if (optionsObj.publicKey === undefined && optionsObj.challenge !== undefined) {
            optionsObj = { publicKey: optionsObj };
        }

        optionsObj.publicKey.challenge = base64UrlToBytes(optionsObj.publicKey.challenge).buffer;

        if (optionsObj.publicKey.allowCredentials) {
            optionsObj.publicKey.allowCredentials.forEach(c => {
                c.id = base64UrlToBytes(c.id).buffer;
            });
        }

        const assertion = await navigator.credentials.get({ publicKey: optionsObj.publicKey });

        return {
            id: assertion.id,
            rawId: bytesToBase64Url(assertion.rawId),
            type: assertion.type,
            response: {
                authenticatorData: bytesToBase64Url(assertion.response.authenticatorData),
                clientDataJSON: bytesToBase64Url(assertion.response.clientDataJSON),
                signature: bytesToBase64Url(assertion.response.signature),
                userHandle: assertion.response.userHandle ? bytesToBase64Url(assertion.response.userHandle) : null
            }
        };
    }, // 👈 A clean comma separating login from submitPostback

    submitPostback: function (actionUrl, payloadString, challengeString) {
        const form = document.createElement('form');
        form.method = 'POST';
        form.action = actionUrl;
        form.style.display = 'none';

        // Hidden input 1: Contains the cryptographic biometric device response packet
        const payloadInput = document.createElement('input');
        payloadInput.type = 'hidden';
        payloadInput.name = 'assertionJsonPayload';
        payloadInput.value = payloadString;
        form.appendChild(payloadInput);

        // 🌟 NEW: Hidden input 2: Contains the transient challenge token to completely bypass Session reliance!
        if (challengeString) {
            const challengeInput = document.createElement('input');
            challengeInput.type = 'hidden';
            challengeInput.name = 'loginChallenge';
            challengeInput.value = challengeString;
            form.appendChild(challengeInput);
        }

        document.body.appendChild(form);
        form.submit(); 
    }
}; // 👈 Closes line 16 object perfectly!
