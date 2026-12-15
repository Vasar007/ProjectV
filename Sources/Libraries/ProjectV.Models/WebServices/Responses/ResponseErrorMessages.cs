namespace ProjectV.Models.WebServices.Responses
{
    public static class ResponseErrorMessages
    {
        public const string MissingSignupDetails = "Missing sign up details";
        public const string SignupDisabled = "Sign up option is currently disabled";
        public const string UserNameTaken = "User already exists with the same user name";
        public const string PasswordMismatch = "Password and confirm password do not match";
        public const string WeakPassword = "Password is weak";
        public const string UserSaveFailed = "Unable to save the user";

        public const string MissingLoginDetails = "Missing login details";
        public const string UserNameNotFound = "User name not found";
        public const string InvalidPassword = "Invalid password";
        public const string TokenGenerationFailed = "Failed to generate tokens";
        public const string LogoutFailed = "Unable to logout user";

        public const string MissingRefreshTokenDetails = "Missing refresh token details";
        public const string RefreshTokenNotFound = "Invalid request or user is already logged out";
        public const string InvalidRefreshToken = "Invalid refresh token";
        public const string RefreshTokenExpired = "Refresh token has expired";

        public const string MissingConfiguration = "Config request failed.";
        public const string ProcessingRequestFailed = "The service did not return a job result.";

        public const string SystemUserAuthenticationDisabled =
            "Cannot get authorization tokens: system user cannot be used.";
        public const string InvalidAuthorizationTokens = "Cannot get authorization tokens: tokens are invalid.";
        public const string MissingSystemUser = "Cannot get authorization tokens: no system user specified.";
    }
}
