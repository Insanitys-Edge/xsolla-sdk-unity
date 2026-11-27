using NUnit.Framework;
using Xsolla.SDK.Common;
using Xsolla.SDK.Login;

namespace Xsolla.SDK.Tests
{
	/// <summary>
	/// <see cref="XsollaLoginClient.LoginWithXsollaId(XsollaClientConfiguration, System.Action{XsollaLoginToken, XsollaLoginClientError})"/>
	/// against a mock platform client: what the public API sends down, and how it hands the answer back.
	/// </summary>
	[TestFixture]
	public class XsollaIdLoginClientTests
	{
		private MockLoginClient _platformClient;

		[SetUp]
		public void SetUp()
		{
			_platformClient = new MockLoginClient();
			XsollaLoginClientFactory.Override = () => _platformClient;
		}

		[TearDown]
		public void TearDown()
		{
			XsollaLoginClientFactory.Override = null;
		}

		private static XsollaLoginClient CreateClient(XsollaClientConfiguration configuration) =>
			XsollaLoginClient.Builder.Create().SetConfiguration(configuration).Build();

		[Test]
		public void LoginWithXsollaId_WithConfiguration_PassesThatConfigurationToThePlatformClient()
		{
			var client = CreateClient(XsollaIdTestSupport.CreateConfiguration());
			var configuration = XsollaIdTestSupport.CreateConfiguration();

			client.LoginWithXsollaId(configuration, (token, error) => { });

			CollectionAssert.AreEqual(new[] { nameof(IXsollaLoginClient.LoginWithXsollaId) }, _platformClient.Calls);
			Assert.AreSame(configuration, _platformClient.LastConfiguration);
		}

		[Test]
		public void LoginWithXsollaId_WithoutConfiguration_PassesTheClientConfigurationToThePlatformClient()
		{
			var configuration = XsollaIdTestSupport.CreateConfiguration();
			var client = CreateClient(configuration);

			client.LoginWithXsollaId((token, error) => { });

			CollectionAssert.AreEqual(new[] { nameof(IXsollaLoginClient.LoginWithXsollaId) }, _platformClient.Calls);
			Assert.AreSame(configuration, _platformClient.LastConfiguration);
		}

		[Test]
		public void LoginWithXsollaId_WhenThePlatformClientSignsIn_ReturnsItsTokenAndNoError()
		{
			var expectedToken = new XsollaLoginToken("xsolla-id-access", "xsolla-id-refresh", 1800000000);
			_platformClient.TokenToReturn = expectedToken;

			var callbacks = 0;
			XsollaLoginToken receivedToken = null;
			XsollaLoginClientError receivedError = null;

			CreateClient(XsollaIdTestSupport.CreateConfiguration()).LoginWithXsollaId((token, error) =>
			{
				callbacks++;
				receivedToken = token;
				receivedError = error;
			});

			Assert.AreEqual(1, callbacks);
			Assert.AreSame(expectedToken, receivedToken);
			Assert.IsNull(receivedError);
		}

		[Test]
		public void LoginWithXsollaId_WhenThePlatformClientFails_ReturnsItsMessageAndNoToken()
		{
			_platformClient.ErrorToReturn = "Cancel";

			var callbacks = 0;
			XsollaLoginToken receivedToken = null;
			XsollaLoginClientError receivedError = null;

			CreateClient(XsollaIdTestSupport.CreateConfiguration()).LoginWithXsollaId((token, error) =>
			{
				callbacks++;
				receivedToken = token;
				receivedError = error;
			});

			Assert.AreEqual(1, callbacks);
			Assert.IsNull(receivedToken);
			Assert.IsNotNull(receivedError);
			Assert.AreEqual("Cancel", receivedError.message);
		}

		[Test]
		public void LoginWithXsollaId_StartsNoOtherSignIn()
		{
			var client = CreateClient(XsollaIdTestSupport.CreateConfiguration());

			client.LoginWithXsollaId((token, error) => { });
			client.LoginWithXsollaId(XsollaIdTestSupport.CreateConfiguration(), (token, error) => { });

			CollectionAssert.AreEqual(
				new[] { nameof(IXsollaLoginClient.LoginWithXsollaId), nameof(IXsollaLoginClient.LoginWithXsollaId) },
				_platformClient.Calls,
				"LoginWithXsollaId must not go through Login, LoginSilently or LoginWithSocialAccount");
		}

		[Test]
		public void LoginWithXsollaId_WithoutCompletionHandler_DoesNotThrow()
		{
			var client = CreateClient(XsollaIdTestSupport.CreateConfiguration());

			Assert.DoesNotThrow(() => client.LoginWithXsollaId(null));

			_platformClient.ErrorToReturn = "failed";
			Assert.DoesNotThrow(() => client.LoginWithXsollaId(XsollaIdTestSupport.CreateConfiguration(), null));
		}
	}
}
