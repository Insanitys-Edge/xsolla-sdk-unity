using NUnit.Framework;
using Xsolla.Auth;
using Xsolla.Core;
using static Xsolla.SDK.Tests.XsollaIdTestSupport;

namespace Xsolla.SDK.Tests
{
	/// <summary>
	/// The Xsolla ID sign-in below the login client: the provider name, the sign-in page URLs, the Win/Mac
	/// authenticator with the browser and Editor deep link mocked, and the WebGL authenticator with the bridge to the
	/// page's JavaScript mocked.
	/// </summary>
	[TestFixture]
	public class XsollaIdAuthenticatorTests
	{
		private XsollaIdSandbox _sandbox;

		[SetUp]
		public void SetUp()
		{
			_sandbox = new XsollaIdSandbox();
			_sandbox.EditorHandler.DeeplinkUrl = RedirectUrl;
		}

		[TearDown]
		public void TearDown()
		{
			_sandbox.Dispose();
		}

		private static StandaloneWidgetAuthenticator CreateStandalone(XsollaSettings settings, AuthenticatorResult result, SocialProvider provider) =>
			new StandaloneWidgetAuthenticator(settings, result.OnSuccess, result.OnError, result.OnCancel, locale: "de_DE", SdkType.Login, provider);

		private static WebglWidgetAuthenticator CreateWebgl(XsollaSettings settings, AuthenticatorResult result, SocialProvider provider) =>
			new WebglWidgetAuthenticator(settings, result.OnSuccess, result.OnError, result.OnCancel, locale: "de_DE", provider);

		// Provider name.

		[Test]
		public void XsollaProvider_HasTheLoginApiName()
		{
			Assert.AreEqual("xsolla", SocialProvider.Xsolla.ToApiParameter());
		}

		[Test]
		public void XsollaProvider_LeavesTheExistingProviderValuesAsTheyWere()
		{
			Assert.AreEqual(0, (int)SocialProvider.None);
			Assert.AreEqual(32, (int)SocialProvider.Apple);
			Assert.AreEqual(33, (int)SocialProvider.Xsolla);
			Assert.AreEqual("apple", SocialProvider.Apple.ToApiParameter());
		}

		// Sign-in page URLs.

		[Test]
		public void GetSocialNetworkAuthUrl_ForXsolla_IsTheOAuth2XsollaIdPage()
		{
			var url = XsollaAuth.GetSocialNetworkAuthUrl(CreateSettings(), SocialProvider.Xsolla, RedirectUrl, "state-0123456789");
			var query = QueryOf(url);

			Assert.AreEqual(OAuth2XsollaIdPage, PathOf(url));
			Assert.AreEqual(OAuthClientId.ToString(), query["client_id"]);
			Assert.AreEqual("state-0123456789", query["state"]);
			Assert.AreEqual("code", query["response_type"]);
			Assert.AreEqual(RedirectUrl, query["redirect_uri"]);
			Assert.AreEqual("offline", query["scope"]);
		}

		[Test]
		public void GetSocialNetworkJwtAuthUrl_ForXsolla_IsTheJwtXsollaIdPage()
		{
			var url = XsollaAuth.GetSocialNetworkJwtAuthUrl(CreateSettings(NoOAuthClient), SocialProvider.Xsolla, RedirectUrl);
			var query = QueryOf(url);

			Assert.AreEqual(JwtXsollaIdPage, PathOf(url));
			Assert.AreEqual(LoginId, query["projectId"]);
			Assert.AreEqual(RedirectUrl, query["login_url"]);
			Assert.IsFalse(query.ContainsKey("client_id"));
			Assert.IsFalse(query.ContainsKey("state"), "the JWT flow carries no state");
		}

		[Test]
		public void GetSocialNetworkJwtAuthUrl_EncodesALoginUrlThatHasItsOwnQuery()
		{
			const string loginUrl = "https://game.example/callback?from=sdk&x=1";

			var url = XsollaAuth.GetSocialNetworkJwtAuthUrl(CreateSettings(NoOAuthClient), SocialProvider.Xsolla, loginUrl);

			StringAssert.Contains("login_url=https%3A%2F%2Fgame.example%2Fcallback%3Ffrom%3Dsdk%26x%3D1", url);
			Assert.AreEqual(loginUrl, QueryOf(url)["login_url"]);
			Assert.IsFalse(QueryOf(url).ContainsKey("x"), "the login URL's own parameters must not leak into the sign-in URL");
		}

		[Test]
		public void Factory_InTheEditor_CreatesTheWinMacAuthenticatorForXsollaId()
		{
			var authenticator = new WidgetAuthenticatorFactory().Create(
				CreateSettings(), onSuccess: null, onError: null, onCancel: null, locale: null, SdkType.Login, SocialProvider.Xsolla);

			Assert.IsInstanceOf<StandaloneWidgetAuthenticator>(authenticator);
		}

		// Win/Mac authenticator.

		[Test]
		public void Standalone_XsollaIdWithOAuthClient_OpensTheOAuth2XsollaIdPageInsteadOfTheWidget()
		{
			var result = new AuthenticatorResult();

			CreateStandalone(CreateSettings(), result, SocialProvider.Xsolla).Launch();

			Assert.AreEqual(1, _sandbox.OpenedUrls.Count);
			var url = _sandbox.OpenedUrls[0];
			var query = QueryOf(url);
			Assert.AreEqual(OAuth2XsollaIdPage, PathOf(url));
			Assert.AreEqual(OAuthClientId.ToString(), query["client_id"]);
			Assert.AreEqual("code", query["response_type"]);
			Assert.AreEqual("offline", query["scope"]);
			Assert.AreEqual(RedirectUrl, query["redirect_uri"], "the redirect comes back through the Editor deep link");
			Assert.That(query["state"], Is.Not.Empty, "the sign-in sends a state to check on the redirect");
			Assert.AreEqual(0, result.Callbacks);
		}

		[Test]
		public void Standalone_XsollaIdWithoutOAuthClient_OpensTheJwtXsollaIdPage()
		{
			CreateStandalone(CreateSettings(NoOAuthClient), new AuthenticatorResult(), SocialProvider.Xsolla).Launch();

			Assert.AreEqual(1, _sandbox.OpenedUrls.Count);
			var url = _sandbox.OpenedUrls[0];
			Assert.AreEqual(JwtXsollaIdPage, PathOf(url));
			Assert.AreEqual(LoginId, QueryOf(url)["projectId"]);
			Assert.AreEqual(RedirectUrl, QueryOf(url)["login_url"]);
		}

		[Test]
		public void Standalone_NoProvider_StillOpensTheLoginWidget()
		{
			CreateStandalone(CreateSettings(), new AuthenticatorResult(), SocialProvider.None).Launch();

			Assert.AreEqual(1, _sandbox.OpenedUrls.Count);
			var url = _sandbox.OpenedUrls[0];
			var query = QueryOf(url);
			Assert.AreEqual(LoginWidgetPage, PathOf(url));
			Assert.AreEqual(LoginId, query["projectId"]);
			Assert.AreEqual(OAuthClientId.ToString(), query["client_id"]);
			Assert.AreEqual("de_DE", query["locale"]);
		}

		[Test]
		public void Standalone_XsollaId_ListensForTheRedirectUntilItArrives()
		{
			CreateStandalone(CreateSettings(), new AuthenticatorResult(), SocialProvider.Xsolla).Launch();
			Assert.AreEqual(1, _sandbox.EditorHandler.SubscriberCount);

			_sandbox.EditorHandler.OnDeeplinkEvent($"{RedirectUrl}?error=access_denied");
			Assert.AreEqual(0, _sandbox.EditorHandler.SubscriberCount);
		}

		[Test]
		public void Standalone_XsollaId_RefusesACodeRedirectWithAnotherState()
		{
			var result = new AuthenticatorResult();
			CreateStandalone(CreateSettings(), result, SocialProvider.Xsolla).Launch();

			_sandbox.EditorHandler.OnDeeplinkEvent($"{RedirectUrl}?code=abc123&state=not-the-state-sent");

			Assert.AreEqual(0, result.Successes, "the code must not be exchanged");
			Assert.AreEqual(1, result.Errors.Count);
			StringAssert.Contains("does not carry the state", result.Errors[0].errorMessage);
		}

		[Test]
		public void Standalone_XsollaIdWithoutOAuthClient_TokenRedirectSavesTheTokenAndSucceeds()
		{
			var settings = CreateSettings(NoOAuthClient);
			var result = new AuthenticatorResult();
			CreateStandalone(settings, result, SocialProvider.Xsolla).Launch();

			_sandbox.EditorHandler.OnDeeplinkEvent($"{RedirectUrl}?token={Jwt}");

			Assert.AreEqual(1, result.Successes);
			Assert.AreEqual(1, result.Callbacks);
			Assert.AreEqual(Jwt, settings.XsollaToken.AccessToken);
			Assert.IsFalse(settings.XsollaToken.IsBasedOnDeviceId);
		}

		[Test]
		public void Standalone_XsollaId_ErrorRedirectReportsItsCodeAndDescription()
		{
			var result = new AuthenticatorResult();
			CreateStandalone(CreateSettings(), result, SocialProvider.Xsolla).Launch();

			_sandbox.EditorHandler.OnDeeplinkEvent($"{RedirectUrl}?error=access_denied&error_code=010-011&error_description=User+cancelled");

			Assert.AreEqual(1, result.Errors.Count);
			Assert.AreEqual(1, result.Callbacks);
			Assert.AreEqual("010-011", result.Errors[0].errorCode);
			Assert.AreEqual("User cancelled", result.Errors[0].errorMessage);
		}

		// WebGL authenticator, with the bridge to login.jslib mocked.

		[Test]
		public void Webgl_XsollaId_AsksThePageForTheXsollaPopup()
		{
			_sandbox.UsedWebCallbacks = true;

			CreateWebgl(CreateSettings(), new AuthenticatorResult(), SocialProvider.Xsolla).Launch();

			Assert.AreEqual(1, _sandbox.WebGLHandler.LoginPopups.Count);
			Assert.AreEqual((LoginId, "de_DE", "xsolla"), _sandbox.WebGLHandler.LoginPopups[0]);
			CollectionAssert.IsEmpty(_sandbox.WebGLHandler.OtherCalls);
			CollectionAssert.IsEmpty(_sandbox.OpenedUrls, "WebGL opens its own pop-up, not a browser URL");
		}

		[Test]
		public void Webgl_NoProvider_AsksThePageForTheWidgetPopup()
		{
			_sandbox.UsedWebCallbacks = true;

			CreateWebgl(CreateSettings(), new AuthenticatorResult(), SocialProvider.None).Launch();

			Assert.AreEqual(1, _sandbox.WebGLHandler.LoginPopups.Count);
			Assert.AreEqual((LoginId, "de_DE", ""), _sandbox.WebGLHandler.LoginPopups[0]);
		}

		[Test]
		public void Webgl_XsollaId_TokenFromThePopupSavesTheTokenAndSucceeds()
		{
			_sandbox.UsedWebCallbacks = true;
			var settings = CreateSettings(NoOAuthClient);
			var result = new AuthenticatorResult();
			CreateWebgl(settings, result, SocialProvider.Xsolla).Launch();

			XsollaWebCallbacks.Instance.PublishWidgetAuthSuccess(Jwt);

			Assert.AreEqual(1, result.Successes);
			Assert.AreEqual(1, result.Callbacks);
			Assert.AreEqual(Jwt, settings.XsollaToken.AccessToken);
		}

		[Test]
		public void Webgl_XsollaId_ClosedPopupCancels()
		{
			_sandbox.UsedWebCallbacks = true;
			var result = new AuthenticatorResult();
			CreateWebgl(CreateSettings(), result, SocialProvider.Xsolla).Launch();

			XsollaWebCallbacks.Instance.PublishWidgetAuthCancel();

			Assert.AreEqual(1, result.Cancels);
			Assert.AreEqual(1, result.Callbacks);
		}
	}
}
