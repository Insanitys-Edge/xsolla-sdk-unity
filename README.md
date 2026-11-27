# Xsolla Mobile SDK for Unity

![License](https://img.shields.io/github/license/xsolla/xsolla-sdk-unity)
![Latest release](https://img.shields.io/github/v/release/xsolla/xsolla-sdk-unity)
[![Unity 2022.3+](https://img.shields.io/badge/Unity-2022.3%2B-orange.svg)](https://unity.com)
[![C#](https://img.shields.io/badge/C%23-blue.svg)](https://docs.microsoft.com/en-us/dotnet/csharp/)
[![UPM compatible](https://img.shields.io/badge/UPM-compatible-brightgreen.svg)](https://docs.unity3d.com/Manual/upm-ui.html)

Pre-built Unity SDK for integrating in-game payments into your app via Xsolla Pay Station.

## SDK Explorer

See exactly how payments work before writing a single line of code. The SDK Explorer lets you walk through authentication, catalog loading, purchasing, and finalization — all in an interactive environment.

[![SDK Explorer — interactive demo of Xsolla Mobile SDK payment flow](readme-assets~/explorer.png)](https://developers.xsolla.com/sdk/demo/)

[**Integrate Now →**](https://developers.xsolla.com/sdk/demo/)

## Essential Links

- [SDK Explorer](https://developers.xsolla.com/sdk/demo/) — interactive demo
- [SDK Documentation](https://developers.xsolla.com/sdk/) — full integration guide
- [Demo App](https://github.com/xsolla/xsolla-sdk-demo) — sample project

## Overview

Xsolla Mobile SDK provides a Unity IAP-compatible purchasing module for in-game purchases via Xsolla Pay Station. It integrates with Unity's standard `IStoreListener` pattern so the purchase flow feels familiar to Unity developers.

**Key features:**

- 1000+ payment methods across 200+ geographies
- 130+ currencies including local and alternative payment methods
- Built-in anti-fraud protection
- 25+ languages supported out of the box
- Player authentication (Xsolla Login widget, Xsolla ID, social login, custom tokens)
- Product catalog and virtual items
- Buy Button and Web Shop integration

## Requirements

- Unity 2022.3 LTS or later
- Unity IAP (`com.unity.purchasing`) 4.13.0+ (5.x is not supported)

## Installation

Add the package via Unity Package Manager using the Git URL:

1. In Unity, go to **Window > Package Manager**
2. Click **+** > **Add package from git URL...**
3. Enter:
   ```
   https://github.com/xsolla/xsolla-sdk-unity.git
   ```
4. Click **Add**

## Quick Start

### 1. Connect

Configure the SDK with your project credentials, set up a purchase listener (see step 4), and initialize Unity Purchasing:

```csharp
using UnityEngine;
using UnityEngine.Purchasing;
using Xsolla.SDK.Common;
using Xsolla.SDK.UnityPurchasing;

var settings = XsollaClientSettings.Builder.Create()
    .SetProjectId(77640)
    .SetLoginId("026201e3-7e40-11ea-a85b-42010aa80004")
    .Build();

var configuration = XsollaClientConfiguration.Builder.Create()
    .SetSettings(settings)
    .SetSandbox(true)
    .Build();

var module = XsollaPurchasingModule.Builder.Create()
    .SetConfiguration(configuration)
    .Build();

var builder = ConfigurationBuilder.Instance(module);
builder.AddProduct("com.xsolla.crystals.10", ProductType.Consumable);
// ...more products

UnityPurchasing.Initialize(this, builder); // `this` implements IStoreListener
```

### 2. Handle Initialization

Store the controller and Xsolla extensions when Unity Purchasing is ready:

```csharp
private IStoreController _storeController;
private IXsollaPurchasingStoreExtension _xsollaExtensions;

public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
{
    _storeController = controller;
    _xsollaExtensions = extensions.GetExtension<IXsollaPurchasingStoreExtension>();

    // Products are now available via controller.products.all
}

public void OnInitializeFailed(InitializationFailureReason error, string message)
{
    // Handle error
}
```

### 3. Purchase

Initiate a purchase using the store controller:

```csharp
Product product = _storeController.products.WithID("com.xsolla.crystals.10");
_storeController.InitiatePurchase(product);
```

### 4. Finalize

Handle completed transactions in `ProcessPurchase`, validate the receipt, and confirm:

```csharp
public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
{
    _xsollaExtensions.GetValidator().Validate(args.purchasedProduct.receipt, (success, error) =>
    {
        if (success)
        {
            // Award the product to the user
            _storeController.ConfirmPendingPurchase(args.purchasedProduct);
        }
    });

    return PurchaseProcessingResult.Pending;
}

public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
{
    // Handle error
}
```

> For the full integration guide, see the [SDK Documentation](https://developers.xsolla.com/sdk/).

## Sign in with Xsolla ID

Xsolla ID is the Xsolla account players use across Xsolla products. `XsollaLoginClient.LoginWithXsollaId` takes the player straight to the Xsolla ID sign-in page, skipping the Xsolla Login widget.

| Platform | Support |
| --- | --- |
| Windows, macOS | Yes. The page opens in the system browser, and the redirect comes back the way it does for the Xsolla Login widget. |
| WebGL | Yes. The page opens in the same pop-up as the Xsolla Login widget. |
| Unity Editor | Only with a deep link URL set for the Editor. Without one, the call fails; it does not fall back to a device ID sign-in. |
| Android, iOS | No: the native Xsolla SDK exposes no Xsolla ID sign-in to Unity, so the call fails. Use `Login()`: with Xsolla enabled in the Login project, the Xsolla Login widget offers Xsolla ID among its social sign-ins. |

### Set up the Login project

In Publisher Account, open your Login project and click **Configure**:

1. Make sure Xsolla Wallet authentication is turned off. Xsolla ID works only while it is off, and it is off by default for new projects.
   > **Warning:** Turning off Xsolla Wallet authentication is permanent. To turn it back on, you must contact your Customer Success Manager.
2. Under **Authentication > Social login**, select **Xsolla**, click the ⚙ icon, and click **Connect**.
3. Under **Authentication > Callback URLs**, list the redirect URL the SDK uses:
   - Windows, macOS: the same redirect URL you use for the Xsolla Login widget.
   - WebGL: `<your page origin>/xl-widget.html`, the proxy page the SDK adds to WebGL builds.

See [How to integrate user authentication via Xsolla ID](https://developers.xsolla.com/authenticate-users/login/how-to/xsolla-id-login/).

### Sign in

```csharp
using UnityEngine;
using Xsolla.SDK.Common;
using Xsolla.SDK.Login;

var settings = XsollaClientSettings.Builder.Create()
    .SetProjectId(77640)
    .SetLoginId("026201e3-7e40-11ea-a85b-42010aa80004")
    .SetOAuthClientId(57) // optional: without an OAuth 2.0 client, sign-in returns a JWT with no refresh token
    .Build();

var configuration = XsollaClientConfiguration.Builder.Create()
    .SetSettings(settings)
    .SetSandbox(true)
    .Build();

var loginClient = XsollaLoginClient.Builder.Create()
    .SetConfiguration(configuration)
    .Build();

// Reuse a saved session if there is one, otherwise ask the player to sign in with Xsolla ID.
loginClient.LoginSilently((token, error) =>
{
    if (error == null)
    {
        OnSignedIn(token);
        return;
    }

    loginClient.LoginWithXsollaId((xsollaIdToken, xsollaIdError) =>
    {
        if (xsollaIdError != null)
        {
            // "Cancel" when the player closed the sign-in page.
            Debug.LogWarning($"Xsolla ID sign-in failed: {xsollaIdError.message}");
            return;
        }

        OnSignedIn(xsollaIdToken);
    });
});
```

`OnSignedIn` stands for your own code. To make purchases as that player, pass `token.accessToken` to `XsollaClientConfiguration.Builder.SetAccessToken` before you initialize Unity Purchasing, or to `XsollaStoreClient.UpdateAccessToken` afterwards.

If **Embed social network JWT token** is on under **Authentication > Social login**, the user JWT carries the player's Xsolla ID token. The SDK already keeps that embedded token fresh when it restores a saved session.

## Running the tests

Edit Mode tests for Xsolla ID sign-in live in `Tests/Editor` (assembly `Xsolla.SDK.Tests`). They mock the platform login client, the browser, the Editor deep link and the WebGL bridge to the page's JavaScript, so they make no network calls and open no browser. They save and restore the PlayerPrefs keys a sign-in writes.

To run them in a project that installs this package, list the package as testable in `Packages/manifest.json`:

```json
{
  "dependencies": { "com.xsolla.sdk": "https://github.com/xsolla/xsolla-sdk-unity.git" },
  "testables": [ "com.xsolla.sdk" ]
}
```

Then open **Window > General > Test Runner**, select **EditMode**, and run the `Xsolla.SDK.Tests` assembly.

## Support

- **GitHub Issues:** [github.com/xsolla/xsolla-sdk-unity/issues](https://github.com/xsolla/xsolla-sdk-unity/issues)
- **Developer portal:** [developers.xsolla.com](https://developers.xsolla.com)

## License

Apache 2.0 License. See [LICENSE](./LICENSE).