namespace ProjectV.Models.WebServices.Responses
{
    public static class ResponseErrorCodes
    {
        public const string MissingSignupDetails = "S01";
        public const string SignupDisabled = "S02";
        public const string UserNameTaken = "S03";
        public const string PasswordMismatch = "S04";
        public const string WeakPassword = "S05";
        public const string UserSaveFailed = "S06";

        public const string MissingLoginDetails = "L01";
        public const string UserNameNotFound = "L02";
        public const string InvalidPassword = "L03";
        public const string TokenGenerationFailed = "L04";
        public const string LogoutFailed = "L05";

        public const string MissingRefreshTokenDetails = "R01";
        public const string RefreshTokenNotFound = "R02";
        public const string InvalidRefreshToken = "R03";
        public const string RefreshTokenExpired = "R04";

        public const string MissingConfiguration = "C01";
        public const string ConfigurationRequestFailed = "C02";

        public const string ProcessingRequestFailed = "P01";

        public const string SystemUserAuthenticationDisabled = "T01";
        public const string AuthorizationTokensUnavailable = "T02";
    }
}
