using System;
using Xsolla.SDK.Common;

namespace Xsolla.SDK.Login
{
    internal class XsollaLoginClientHelpers
    {
        public const string Tag = "XsollaStoreClientHelpers";

        /// <summary>
        /// Why <c>LoginWithXsollaId</c> fails on a platform whose sign-in runs in the native Xsolla SDK.
        /// </summary>
        public static string XsollaIdNotSupportedMessage(string platform) =>
            $"Xsolla ID sign-in is not supported on {platform}: the native Xsolla SDK exposes no Xsolla ID sign-in to Unity. " +
            "Call Login() instead; with Xsolla enabled under Social login in the Login project, " +
            "the Xsolla Login widget offers Xsolla ID among its social sign-ins.";
        
        public static XsollaLoginToken JsonToToken(string json)
        {
            return XsollaClientHelpers.FromJson<XsollaLoginToken>(json);
        }
        
        public static XsollaLoginClientWebViewDismissUrl JsonToWebViewDismissUrl(string json)
        {
            return XsollaClientHelpers.FromJson<XsollaLoginClientWebViewDismissUrl>(json);
        }
        
        public static XsollaLoginToken JsonToLoginTokenInfo(string json)
        {
            var token = XsollaClientHelpers.FromJson<XsollaLoginClientTokenInfo>(json);
            var tsExpires = new DateTimeOffset(DateTime.Now.AddSeconds((double)token.expiresIn)).ToUnixTimeSeconds();
            return new XsollaLoginToken(token.accessToken, token.refreshToken, tsExpires);
        }
    }
}