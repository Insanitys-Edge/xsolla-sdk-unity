using NUnit.Framework;
using Xsolla.SDK.Login;
using static Xsolla.SDK.Tests.XsollaIdTestSupport;

namespace Xsolla.SDK.Tests
{
	/// <summary>
	/// <c>LoginWithXsollaId</c> of each platform login client, with the browser, the Editor deep link and PlayerPrefs
	/// mocked by <see cref="XsollaIdSandbox"/>.
	/// </summary>
	[TestFixture]
	public class XsollaIdPlatformClientTests
	{
		private XsollaIdSandbox _sandbox;

		[SetUp]
		public void SetUp()
		{
			_sandbox = new XsollaIdSandbox();
		}

		[TearDown]
		public void TearDown()
		{
			_sandbox.Dispose();
		}

		private static SignInResult SignIn(IXsollaLoginClient client, int oauthClientId = OAuthClientId)
		{
			var result = new SignInResult();
			client.LoginWithXsollaId(CreateConfiguration(oauthClientId), result.OnSuccess, result.OnError);
			return result;
		}

		// Android and iOS: the native SDK exposes no Xsolla ID sign-in, so the clients fail and point to Login().

		[Test]
		public void Android_LoginWithXsollaId_FailsAndPointsToLogin()
		{
			var result = SignIn(new XsollaLoginClientImplAndroid());

			Assert.AreEqual(1, result.Callbacks);
			Assert.IsNull(result.Token);
			StringAssert.Contains("not supported on Android", result.Error);
			StringAssert.Contains("Login()", result.Error);
			CollectionAssert.IsEmpty(_sandbox.OpenedUrls);
		}

		[Test]
		public void IOS_LoginWithXsollaId_FailsAndPointsToLogin()
		{
			var result = SignIn(new XsollaLoginClientImplIOS());

			Assert.AreEqual(1, result.Callbacks);
			Assert.IsNull(result.Token);
			StringAssert.Contains("not supported on iOS", result.Error);
			StringAssert.Contains("Login()", result.Error);
			CollectionAssert.IsEmpty(_sandbox.OpenedUrls);
		}

		[Test]
		public void Fake_LoginWithXsollaId_ReturnsAnEmptyToken()
		{
			var result = SignIn(new XsollaLoginClientImplFake());

			Assert.AreEqual(1, result.Callbacks);
			Assert.IsNull(result.Error);
			Assert.IsNotNull(result.Token);
			Assert.AreEqual(string.Empty, result.Token.accessToken);
		}

		// Win/Mac/WebGL client, run in the Editor.

		[Test]
		public void Standalone_InEditorWithoutDeepLink_FailsWithoutOpeningTheBrowser()
		{
			_sandbox.EditorHandler.DeeplinkUrl = null;

			var result = SignIn(new XsollaLoginClientImplStandalone());

			Assert.AreEqual(1, result.Callbacks);
			Assert.IsNull(result.Token);
			StringAssert.Contains("deep link", result.Error);
			CollectionAssert.IsEmpty(_sandbox.OpenedUrls, "without a deep link the redirect could never come back");
			Assert.AreEqual(0, _sandbox.EditorHandler.SubscriberCount);
		}

		[Test]
		public void Standalone_InEditorWithDeepLink_OpensTheXsollaIdPageAndWaitsForTheRedirect()
		{
			_sandbox.EditorHandler.DeeplinkUrl = RedirectUrl;

			var result = SignIn(new XsollaLoginClientImplStandalone());

			Assert.AreEqual(0, result.Callbacks, "the sign-in waits for its redirect");
			Assert.AreEqual(1, _sandbox.OpenedUrls.Count);

			var url = _sandbox.OpenedUrls[0];
			var query = QueryOf(url);
			Assert.AreEqual(OAuth2XsollaIdPage, PathOf(url));
			Assert.AreEqual(OAuthClientId.ToString(), query["client_id"]);
			Assert.AreEqual(RedirectUrl, query["redirect_uri"]);
			Assert.AreEqual(1, _sandbox.EditorHandler.SubscriberCount, "the sign-in listens for the Editor deep link");
		}

		[Test]
		public void Standalone_WithoutOAuthClient_OpensTheJwtXsollaIdPage()
		{
			_sandbox.EditorHandler.DeeplinkUrl = RedirectUrl;

			SignIn(new XsollaLoginClientImplStandalone(), NoOAuthClient);

			Assert.AreEqual(1, _sandbox.OpenedUrls.Count);
			Assert.AreEqual(JwtXsollaIdPage, PathOf(_sandbox.OpenedUrls[0]));
			Assert.AreEqual(LoginId, QueryOf(_sandbox.OpenedUrls[0])["projectId"]);
		}

		[Test]
		public void Standalone_TokenRedirect_SignsTheUserIn()
		{
			_sandbox.EditorHandler.DeeplinkUrl = RedirectUrl;
			var result = SignIn(new XsollaLoginClientImplStandalone(), NoOAuthClient);

			_sandbox.EditorHandler.OnDeeplinkEvent($"{RedirectUrl}?token={Jwt}");

			Assert.AreEqual(1, result.Callbacks);
			Assert.IsNull(result.Error);
			Assert.IsNotNull(result.Token);
			Assert.AreEqual(Jwt, result.Token.accessToken);
			Assert.AreEqual(0, _sandbox.EditorHandler.SubscriberCount, "the sign-in stops listening once answered");
		}

		[Test]
		public void Standalone_ErrorRedirect_FailsWithItsDescription()
		{
			_sandbox.EditorHandler.DeeplinkUrl = RedirectUrl;
			var result = SignIn(new XsollaLoginClientImplStandalone());

			_sandbox.EditorHandler.OnDeeplinkEvent($"{RedirectUrl}?error=access_denied&error_code=010-011&error_description=User+cancelled");

			Assert.AreEqual(1, result.Callbacks);
			Assert.IsNull(result.Token);
			StringAssert.Contains("User cancelled", result.Error);
			Assert.AreEqual(0, _sandbox.EditorHandler.SubscriberCount);
		}

		[Test]
		public void Standalone_SecondSignIn_CancelsTheFirst()
		{
			_sandbox.EditorHandler.DeeplinkUrl = RedirectUrl;

			var first = SignIn(new XsollaLoginClientImplStandalone());
			var second = SignIn(new XsollaLoginClientImplStandalone());

			Assert.AreEqual(1, first.Callbacks);
			Assert.AreEqual("Cancel", first.Error);
			Assert.AreEqual(0, second.Callbacks, "the second sign-in still waits for its redirect");
			Assert.AreEqual(2, _sandbox.OpenedUrls.Count);
		}
	}
}
