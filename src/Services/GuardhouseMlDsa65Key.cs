namespace Guardhouse.SDK.Services;

using Constants;
using Microsoft.IdentityModel.Tokens;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;

/// <summary>Verification-only RFC 9964 key for runtimes without native ML-DSA.</summary>
internal sealed class GuardhouseMlDsa65Key : SecurityKey
{
    private const int PublicKeyBytes = 1952;
    private const int SignatureBytes = 3309;
    private const string AlgorithmName = GuardhouseConstants.Algorithms.MLDSA65;
    private static readonly VerificationFactory Factory = new();
    private readonly MLDsaPublicKeyParameters _publicKey;

    private GuardhouseMlDsa65Key(string kid, byte[] publicKey)
    {
        KeyId = kid;
        _publicKey = MLDsaPublicKeyParameters.FromEncoding(MLDsaParameters.ml_dsa_65, publicKey);
        CryptoProviderFactory = Factory;
    }

    public override int KeySize => PublicKeyBytes * 8;

    public static GuardhouseMlDsa65Key? FromJwk(JsonWebKey jwk)
    {
        if (jwk.Kty != "AKP" || jwk.Alg != AlgorithmName || string.IsNullOrWhiteSpace(jwk.Kid)
            || jwk.Use is not (null or "sig") || jwk.Priv != null
            || (jwk.KeyOps.Count > 0 && !jwk.KeyOps.Contains("verify"))
            || jwk.Pub is not { Length: ((PublicKeyBytes * 8) + 5) / 6 })
        {
            return null;
        }

        try
        {
            var bytes = Base64UrlEncoder.DecodeBytes(jwk.Pub);
            return bytes.Length == PublicKeyBytes && Base64UrlEncoder.Encode(bytes) == jwk.Pub
                ? new GuardhouseMlDsa65Key(jwk.Kid, bytes)
                : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    // Scope the provider to this key. Other keys keep their standard IdentityModel providers.
    private sealed class VerificationFactory : CryptoProviderFactory
    {
        public override bool IsSupportedAlgorithm(string algorithm, SecurityKey key)
        {
            return algorithm == AlgorithmName && key is GuardhouseMlDsa65Key;
        }

        public override SignatureProvider CreateForVerifying(SecurityKey key, string algorithm)
        {
            return CreateForVerifying(key, algorithm, false);
        }

        public override SignatureProvider CreateForVerifying(SecurityKey key, string algorithm, bool cacheProvider)
        {
            return IsSupportedAlgorithm(algorithm, key)
                ? new Verifier((GuardhouseMlDsa65Key)key)
                : throw new NotSupportedException("Expected an ML-DSA-65 public key.");
        }

        public override void ReleaseSignatureProvider(SignatureProvider signatureProvider)
        {
            signatureProvider.Dispose();
        }
    }

    private sealed class Verifier(GuardhouseMlDsa65Key key) : SignatureProvider(key, AlgorithmName)
    {
        public override byte[] Sign(byte[] input)
        {
            throw new NotSupportedException();
        }

        public override bool Verify(byte[] input, byte[] signature)
        {
            return Verify(input, 0, input.Length, signature, 0, signature.Length);
        }

        public override bool Verify(byte[] input, int inputOffset, int inputLength,
            byte[] signature, int signatureOffset, int signatureLength)
        {
            if (signatureLength != SignatureBytes)
            {
                return false;
            }

            // IdentityModel can pass slices of pooled buffers. Only verify the JWS signing input.
            var verifier = new MLDsaSigner(MLDsaParameters.ml_dsa_65, false);
            verifier.Init(false, key._publicKey);
            verifier.BlockUpdate(input, inputOffset, inputLength);
            return verifier.VerifySignature(signature.AsSpan(signatureOffset, signatureLength).ToArray());
        }

        protected override void Dispose(bool disposing) { }
    }
}
