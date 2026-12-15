using System;
using ProjectV.Models.Users;

namespace ProjectV.Models.WebServices.Responses
{
    public sealed class ValidateRefreshTokenResponse : BaseResponse
    {
        public Guid UserId { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public UserId ConvertedUserId => Users.UserId.Wrap(UserId);


        public ValidateRefreshTokenResponse()
        {
        }
    }
}
