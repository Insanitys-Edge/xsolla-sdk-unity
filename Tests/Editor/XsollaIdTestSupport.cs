using System;
using System.Collections.Generic;
using UnityEngine;
using Xsolla.Core;
using Xsolla.SDK.Common;
using Xsolla.SDK.Login;

namespace Xsolla.SDK.Tests
{
	/// <summary>
	/// Values and helpers shared by the Xsolla ID sign-in tests.
	/// </summary>
	internal static class XsollaIdTestSupport
	{
		/// <summary>
		/// A store project ID no real project uses, so the saved session of these tests has a PlayerPrefs key of its own.
		/// </summary>
		public const int ProjectId = 999001;

		public const string LoginId = "11111111-2222-3333-4444-555555555555";
		public const int OAuthClientId = 4242;
		public const int NoOAuthClient = -1;
		public const string RedirectUrl = "http://localhost:3333/xsolla-id-test";
		public const string Jwt = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJ0ZXN0In0.c2lnbmF0dXJl";

		public const string OAuth2XsollaIdPage = "https://login.xsolla.com/api/oauth2/social/xsolla/login_redirect";
		public const string JwtXsollaIdPage = "https://login.xsolla.com/api/social/xsolla/login_redirect";
		public const string LoginWidgetPage = "https://login-widget.xsolla.com/latest/";

		public static XsollaClientConfiguration CreateConfiguration(int oauthClientId = OAuthClientId) =>
			XsollaClientConfiguration.Builder.Create()
				.SetSettings(XsollaClientSettings.Builder.Create()
					.SetProjectId(ProjectId)
					.SetLoginId(LoginId)
					.SetOAuthClientId(oauthClientId)
					.Build())
				.SetSandbox(true)
				.Build();

		public static XsollaSettings CreateSettings(int oauthClientId = OAuthClientId) =>
			new XsollaSettings
			{
				LoginId = LoginId,
				OAuthClientId = oauthClientId,
				StoreProjectId = ProjectId.ToString(),
				InAppBrowserEnabled = false
			};

		/// <summary>
		/// The URL without its query.
		/// </summary>
		public static string PathOf(string url)
		{
			var queryStart = url.IndexOf('?');
			return queryStart < 0 ? url : url.Substring(0, queryStart);
		}

		/// <summary>
		/// The query parameters of the URL, decoded. The first of repeated names wins.
		/// </summary>
		public static Dictionary<string, string> QueryOf(string url)
		{
			var result = new Dictionary<string, string>();
			var queryStart = url.IndexOf('?');
			if (queryStart < 0)
				return result;

			foreach (var pair in url.Substring(queryStart + 1).Split('&'))
			{
				var equals = pair.IndexOf('=');
				var name = equals < 0 ? pair : pair.Substring(0, equals);
				var value = equals < 0 ? string.Empty : Uri.UnescapeDataString(pair.Substring(equals + 1));

				if (!result.ContainsKey(name))
					result[name] = value;
			}

			return result;
		}
	}

	/// <summary>
	/// What a sign-in answered: how many times its callbacks ran, and with which token or error.
	/// </summary>
	internal sealed class SignInResult
	{
		public int Callbacks;
		public XsollaLoginToken Token;
		public string Error;

		public LoginResultFunc OnSuccess => token => { Callbacks++; Token = token; };
		public ErrorFunc OnError => error => { Callbacks++; Error = error; };
	}

	/// <summary>
	/// What an authenticator answered: how many times each of its callbacks ran, and the last error.
	/// </summary>
	internal sealed class AuthenticatorResult
	{
		public int Successes;
		public int Cancels;
		public readonly List<Error> Errors = new List<Error>();

		public int Callbacks => Successes + Cancels + Errors.Count;

		public Action OnSuccess => () => Successes++;
		public Action<Error> OnError => error => Errors.Add(error);
		public Action OnCancel => () => Cancels++;
	}

	/// <summary>
	/// Mock of the platform login client behind <see cref="XsollaLoginClient"/>. Records every call; only
	/// <see cref="LoginWithXsollaId"/> answers, with <see cref="TokenToReturn"/> or <see cref="ErrorToReturn"/>.
	/// </summary>
	internal sealed class MockLoginClient : IXsollaLoginClient
	{
		public readonly List<string> Calls = new List<string>();
		public XsollaClientConfiguration LastConfiguration;

		public XsollaLoginToken TokenToReturn = new XsollaLoginToken("access-token", "refresh-token", 1700000000);

		/// <summary>
		/// When set, <see cref="LoginWithXsollaId"/> fails with it instead of returning <see cref="TokenToReturn"/>.
		/// </summary>
		public string ErrorToReturn;

		public void Login(XsollaClientConfiguration configuration, LoginResultFunc onSuccess, ErrorFunc onError) =>
			Record(nameof(Login), configuration);

		public void LoginSilently(XsollaClientConfiguration configuration, LoginResultFunc onSuccess, ErrorFunc onError) =>
			Record(nameof(LoginSilently), configuration);

		public void LoginWithSocialAccount(XsollaClientConfiguration configuration, string provider, string accountToken, LoginResultFunc onSuccess, ErrorFunc onError) =>
			Record(nameof(LoginWithSocialAccount), configuration);

		public void LoginWithXsollaId(XsollaClientConfiguration configuration, LoginResultFunc onSuccess, ErrorFunc onError)
		{
			Record(nameof(LoginWithXsollaId), configuration);

			if (ErrorToReturn != null)
				onError?.Invoke(ErrorToReturn);
			else
				onSuccess?.Invoke(TokenToReturn);
		}

		public void ClearToken(XsollaClientConfiguration configuration, ClearTokenResultFunc onSuccess, ErrorFunc onError) =>
			Record(nameof(ClearToken), configuration);

		public void RefreshToken(XsollaClientConfiguration configuration, XsollaLoginToken token, LoginResultFunc onSuccess, ErrorFunc onError) =>
			Record(nameof(RefreshToken), configuration);

		private void Record(string call, XsollaClientConfiguration configuration)
		{
			Calls.Add(call);
			LastConfiguration = configuration;
		}
	}

	/// <summary>
	/// Mock of the Editor's deep link handler: the way a sign-in redirect reaches the SDK in the Editor.
	/// <see cref="OnDeeplinkEvent"/> delivers a redirect to whoever subscribed.
	/// </summary>
	internal sealed class MockEditorHandler : IEditorHandler
	{
		private readonly List<Action<string>> _subscribers = new List<Action<string>>();

		public string DeeplinkUrl { get; set; }

		public int SubscriberCount => _subscribers.Count;

		public string GetActiveBuildTargetAsString() => "standalonewindows64";

		public void SubscribeOnDeeplinkEvent(Action<string> callback)
		{
			_subscribers.Remove(callback);
			_subscribers.Add(callback);
		}

		public void UnsubscribeOnDeeplinkEvent(Action<string> callback) => _subscribers.Remove(callback);

		public void OnDeeplinkEvent(string url)
		{
			foreach (var subscriber in _subscribers.ToArray())
				subscriber(url);
		}
	}

	/// <summary>
	/// Mock of the WebGL bridge to the page's JavaScript (<c>login.jslib</c>, <c>paystation.jslib</c>). Records the
	/// login pop-ups asked for, and the name of every other call.
	/// </summary>
	internal sealed class MockWebGLInteropHandler : IWebGLInteropHandler
	{
		public readonly List<(string projectId, string locale, string socialProvider)> LoginPopups =
			new List<(string projectId, string locale, string socialProvider)>();

		public readonly List<string> OtherCalls = new List<string>();

		public string GetUserAgent_()
		{
			OtherCalls.Add(nameof(GetUserAgent_));
			return "test-user-agent";
		}

		public string GetBrowserLanguage_()
		{
			OtherCalls.Add(nameof(GetBrowserLanguage_));
			return "en";
		}

		public void OpenPayStationWidget_(string token, bool sandbox, string sdkType, string engineVersion, string sdkVersion, string applePayMerchantDomain, string appearanceJson, bool externalBrowser, string externalUrl) =>
			OtherCalls.Add(nameof(OpenPayStationWidget_));

		public void ShowPopupAndOpenPayStation_(string url, string popupMessage, string continueButtonText, string cancelButtonText) =>
			OtherCalls.Add(nameof(ShowPopupAndOpenPayStation_));

		public void ClosePayStationWidget_() => OtherCalls.Add(nameof(ClosePayStationWidget_));

		public string OpenXsollaLoginWidgetPopup_(string projectId, string locale, string socialProvider)
		{
			LoginPopups.Add((projectId, locale, socialProvider));
			return string.Empty;
		}

		public string OpenXsollaLoginWidgetPopupWithConfirmation_(string projectId, string locale, string popupMessageText, string continueButtonText, string cancelButtonText)
		{
			OtherCalls.Add(nameof(OpenXsollaLoginWidgetPopupWithConfirmation_));
			return string.Empty;
		}
	}

	/// <summary>
	/// Puts the SDK's global state in a known place for one test and restores it afterwards: URLs the SDK opens are
	/// recorded instead of opening a browser, the Editor deep link and WebGL bridge are mocks, and the PlayerPrefs keys
	/// a sign-in can write are saved and put back.
	/// </summary>
	internal sealed class XsollaIdSandbox : IDisposable
	{
		/// <summary>
		/// The key older SDK versions saved the session under. Loading a session moves it to the project's own key, so
		/// it is saved and restored too: the tests must not take a developer's saved session.
		/// </summary>
		private const string LegacyTokenKey = "XsollaSuperToken";

		private static readonly string TestTokenKey = $"{LegacyTokenKey}-{XsollaIdTestSupport.ProjectId}";

		public readonly List<string> OpenedUrls = new List<string>();
		public readonly MockEditorHandler EditorHandler = new MockEditorHandler();
		public readonly MockWebGLInteropHandler WebGLHandler = new MockWebGLInteropHandler();

		private readonly IEditorHandler _previousEditorHandler;
		private readonly IWebGLInteropHandler _previousWebGLHandler;
		private readonly Dictionary<string, string> _savedPrefs = new Dictionary<string, string>();

		public XsollaIdSandbox()
		{
			foreach (var key in new[] { LegacyTokenKey, TestTokenKey })
				_savedPrefs[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;

			PlayerPrefs.DeleteKey(LegacyTokenKey);
			PlayerPrefs.DeleteKey(TestTokenKey);

			XsollaWebBrowser.OpenUrlOverride = OpenedUrls.Add;

			_previousEditorHandler = EditorProvider.Handler;
			EditorProvider.Register(EditorHandler);

			_previousWebGLHandler = WebGLInteropHProvider.Handler;
			WebGLInteropHProvider.Register(WebGLHandler);
		}

		/// <summary>
		/// Whether a test used <see cref="XsollaWebCallbacks"/>, whose singleton then has to be cleaned up.
		/// </summary>
		public bool UsedWebCallbacks { get; set; }

		public void Dispose()
		{
			// Ends a Win/Mac sign-in still waiting for its redirect, so it cannot answer for the next test's.
			EditorHandler.OnDeeplinkEvent($"{XsollaIdTestSupport.RedirectUrl}?error=test_teardown");

			if (UsedWebCallbacks)
			{
				// Ends a WebGL sign-in still subscribed to the page callbacks, then drops the singleton's GameObject.
				XsollaWebCallbacks.Instance.PublishWidgetAuthCancel();
				UnityEngine.Object.DestroyImmediate(XsollaWebCallbacks.Instance.gameObject);
			}

			XsollaWebBrowser.OpenUrlOverride = null;

			EditorProvider.Unregister(EditorHandler);
			if (_previousEditorHandler != null)
				EditorProvider.Register(_previousEditorHandler);

			WebGLInteropHProvider.Unregister(WebGLHandler);
			if (_previousWebGLHandler != null)
				WebGLInteropHProvider.Register(_previousWebGLHandler);

			foreach (var pref in _savedPrefs)
			{
				if (pref.Value == null)
					PlayerPrefs.DeleteKey(pref.Key);
				else
					PlayerPrefs.SetString(pref.Key, pref.Value);
			}

			PlayerPrefs.Save();
		}
	}
}
