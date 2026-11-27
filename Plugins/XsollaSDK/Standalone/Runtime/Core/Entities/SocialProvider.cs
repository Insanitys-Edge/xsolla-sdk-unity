namespace Xsolla.Core
{
	/// <summary>
	/// Social providers list for Login Social Auth.
	/// See full list in <see href="https://developers.xsolla.com/login-api/jwt/jwt-auth-via-social-network/">Login API documentation</see>.
	/// </summary>
	internal enum SocialProvider
	{
		None,
		Facebook,
		GitHub,
		Google,
		Twitch,
		Twitter,
		Steam,
		Xbox,
		Discord,
		Vk,
		Naver,
		Kakao,
		Baidu,
		Battlenet,
		ChinaTelecom,
		Instagram,
		LinkedIn,
		Odnoklassniki,
		PayPal,
		Pinterest,
		QQ,
		Reddit,
		Vimeo,
		WeChat,
		Weibo,
		Yahoo,
		Amazon,
		Mailru,
		Microsoft,
		Msn,
		Yandex,
		YouTube,
		Apple,
		/// <summary>
		/// Xsolla ID, the Xsolla account players use across Xsolla products. Shows as <b>Xsolla</b> in the
		/// Social login list of the Login project in Publisher Account.
		/// </summary>
		Xsolla
	}
}