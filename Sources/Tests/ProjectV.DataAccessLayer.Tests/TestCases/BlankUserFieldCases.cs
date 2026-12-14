using System.Collections.Generic;
using ProjectV.DataAccessLayer.Tests.Helpers.Generators.Users;
using ProjectV.Tests.Cases;

namespace ProjectV.DataAccessLayer.Tests.TestCases
{
    public sealed record BlankUserField(string UserName, string Password, string PasswordSalt, string ParameterName)
    {
        public override string ToString()
        {
            return $"Blank {ParameterName}";
        }
    }

    internal sealed class BlankUserFieldCases : TestCaseSource<BlankUserField>
    {
        private const string Blank = " ";

        public BlankUserFieldCases()
        {
        }

        protected override IEnumerable<BlankUserField> GetCases()
        {
            yield return new BlankUserField(
                UserName: Blank,
                Password: UserDataGenerator.PasswordHash,
                PasswordSalt: UserDataGenerator.PasswordSalt,
                ParameterName: "userName"
            );
            yield return new BlankUserField(
                UserName: UserDataGenerator.UserName,
                Password: Blank,
                PasswordSalt: UserDataGenerator.PasswordSalt,
                ParameterName: "password"
            );
            yield return new BlankUserField(
                UserName: UserDataGenerator.UserName,
                Password: UserDataGenerator.PasswordHash,
                PasswordSalt: Blank,
                ParameterName: "passwordSalt"
            );
        }
    }
}
