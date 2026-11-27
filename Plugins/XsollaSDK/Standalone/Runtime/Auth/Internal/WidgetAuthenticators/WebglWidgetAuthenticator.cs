using System;
using UnityEngine;
using Xsolla.Core;

namespace Xsolla.Auth
{
	internal class WebglWidgetAuthenticator : IWidgetAuthenticator
	{
		/// <param name="socialProvider">Empty for the Xsolla Login widget, otherwise the API name of the provider whose
		/// sign-in page opens in the pop-up instead, such as `xsolla` for Xsolla ID.</param>
		private static string OpenXsollaLoginWidgetPopup(string projectId, string locale, string socialProvider)
		{
			if (WebGLInteropHProvider.Handler != null)
				return WebGLInteropHProvider.Handler.OpenXsollaLoginWidgetPopup_(projectId, locale, socialProvider);
			
			XDebug.LogError("WebGLInteropHProvider not found: OpenXsollaLoginWidgetPopup");
			return "";
		}

		private static string OpenXsollaLoginWidgetPopupWithConfirmation(string projectId, string locale,
			string popupMessageText, string continueButtonText, string cancelButtonText)
		{
			if (WebGLInteropHProvider.Handler != null)
				return WebGLInteropHProvider.Handler.OpenXsollaLoginWidgetPopupWithConfirmation_(projectId, locale, popupMessageText, continueButtonText, cancelButtonText);
			
			XDebug.LogError("WebGLInteropHProvider not found: OpenXsollaLoginWidgetPopupWithConfirmation");
			return "";
		}

		private readonly Action OnSuccessCallback;
		private readonly Action<Error> OnErrorCallback;
		private readonly Action OnCancelCallback;
		private readonly string Locale;
		private readonly XsollaSettings Settings;

		/// <summary>
		/// <see cref="SocialProvider.None"/> for the Xsolla Login widget, otherwise the provider whose sign-in page opens
		/// in its place, such as Xsolla ID.
		/// </summary>
		private readonly SocialProvider Provider;

		public WebglWidgetAuthenticator(XsollaSettings settings, Action onSuccessCallback, Action<Error> onErrorCallback, Action onCancelCallback, string locale, SocialProvider socialProvider = SocialProvider.None)
		{
			OnSuccessCallback = onSuccessCallback;
			OnErrorCallback = onErrorCallback;
			OnCancelCallback = onCancelCallback;
			Locale = locale;
			Settings = settings;
			Provider = socialProvider;
		}

		public void Launch()
		{
			Screen.fullScreen = false;
			LogMessage("Launch");
			SubscribeToWebCallbacks(Settings);

			OpenImmediately(Settings);
		}

		private void OpenImmediately(XsollaSettings settings)
		{
			if (Provider == SocialProvider.None)
			{
				LogMessage("Open widget without confirmation");
				OpenXsollaLoginWidgetPopup(Settings.LoginId, Locale, socialProvider: "");
			}
			else
			{
				// The proxy page sends the pop-up to the provider's JWT sign-in page, which redirects back to it with a
				// token, as the widget does.
				var providerName = Provider.ToApiParameter();
				LogMessage($"Open {providerName} sign-in without confirmation");
				OpenXsollaLoginWidgetPopup(Settings.LoginId, Locale, providerName);
			}
		}

		private void OnAuthSuccessWebCallbackReceived(string data)
		{
			LogMessage($"OnAuthSuccessWebCallbackReceived. Data: {data}");
			UnsubscribeFromWebCallbacks();
			Settings.XsollaToken.Create(data, isBasedOnDeviceId: false);
			OnSuccessCallback?.Invoke();
		}

		private void OnAuthCancelWebCallbackReceived()
		{
			LogMessage("OnAuthCancelWebCallbackReceived");
			UnsubscribeFromWebCallbacks();
			OnCancelCallback?.Invoke();
		}

		private void OnAuthOpenPopup(XsollaSettings settings, string projectId, string locale)
		{
			LogMessage("OnAuthOpenPopup");
			OpenImmediately(settings);
		}

		private void SubscribeToWebCallbacks(XsollaSettings settings)
		{
			XsollaWebCallbacks.Instance.WidgetAuthSuccess += OnAuthSuccessWebCallbackReceived;
			XsollaWebCallbacks.Instance.WidgetAuthCancel += OnAuthCancelWebCallbackReceived;
			XsollaWebCallbacks.Instance.WidgetOpen += OnAuthOpenPopup;
		}

		private void UnsubscribeFromWebCallbacks()
		{
			XsollaWebCallbacks.Instance.WidgetAuthSuccess -= OnAuthSuccessWebCallbackReceived;
			XsollaWebCallbacks.Instance.WidgetAuthCancel -= OnAuthCancelWebCallbackReceived;
			XsollaWebCallbacks.Instance.WidgetOpen -= OnAuthOpenPopup;
		}

		private void LogMessage(string message)
		{
			XDebug.Log("WebglWidgetAuthenticator: " + message);
		}
	}
}
