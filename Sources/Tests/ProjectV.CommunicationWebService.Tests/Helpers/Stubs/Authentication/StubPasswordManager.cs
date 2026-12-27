using System;
using System.Threading;
using ProjectV.CommonWebApi.Authorization.Passwords;
using ProjectV.Models.Authorization;

namespace ProjectV.CommunicationWebService.Tests.Helpers.Stubs.Authentication
{
    /// <summary>
    /// Holds the first requests for a salt until the given number of sign-ups arrives.
    /// </summary>
    internal sealed class StubPasswordManager : IPasswordManager, IDisposable
    {
        private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(15);

        private readonly PasswordManager _passwords = new();
        private readonly CountdownEvent _signups;

        public StubPasswordManager(int signupCount)
        {
            _signups = new CountdownEvent(signupCount);
        }

        public byte[] GetSecureSalt()
        {
            if (!_signups.IsSet)
            {
                _signups.Signal();
            }

            if (!_signups.Wait(_timeout))
            {
                throw new TimeoutException("The other sign-up did not start.");
            }

            return _passwords.GetSecureSalt();
        }

        public Password HashUsingPbkdf2(Password password, byte[] salt)
        {
            return _passwords.HashUsingPbkdf2(password, salt);
        }

        public bool EnsurePasswordIsStrong(Password password)
        {
            return _passwords.EnsurePasswordIsStrong(password);
        }

        public void Dispose()
        {
            _signups.Dispose();
        }
    }
}
