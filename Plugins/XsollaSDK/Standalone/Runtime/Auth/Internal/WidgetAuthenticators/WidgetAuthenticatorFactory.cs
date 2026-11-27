using System;
using UnityEngine;
using Xsolla.Core;

namespace Xsolla.Auth
{
	internal class WidgetAuthenticatorFactory
	{
		/// <param name="socialProvider">
		/// <see cref="SocialProvider.None"/> opens the Xsolla Login widget. Any other provider skips the widget and
		/// sends the user straight to that provider's sign-in page, for example Xsolla ID for <see cref="SocialProvider.Xsolla"/>.
		/// </param>
		public IWidgetAuthenticator Create(XsollaSettings settings, Action onSuccess, Action<Error> onError, Action onCancel, string locale, SdkType sdkType, SocialProvider socialProvider = SocialProvider.None)
		{
			if (Application.platform == RuntimePlatform.WebGLPlayer)
				return new WebglWidgetAuthenticator(settings, onSuccess, onError, onCancel, locale, socialProvider);

			return new StandaloneWidgetAuthenticator(settings, onSuccess, onError, onCancel, locale, sdkType, socialProvider);
		}
	}
}