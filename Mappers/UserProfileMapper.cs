using DemoSite.Contracts.User;
using DemoSite.Domain.Entities;

namespace DemoSite.Mappers
{
    public static class UserProfileMapper
    {
        public static UserProfileResponse ToResponse(UserProfile profile)
        {
            return new UserProfileResponse
            {
                Id = profile.Id,
                Email = profile.Email,
                FirstName = profile.FirstName,
                LastName = profile.LastName,
                Gender = profile.Gender,
                DateOfBirth = profile.DateOfBirth,
                PhoneNumber = profile.PhoneNumber,
                AlternatePhoneNumber = profile.AlternatePhoneNumber,
                AddressLine1 = profile.AddressLine1,
                AddressLine2 = profile.AddressLine2,
                City = profile.City,
                State = profile.State,
                PostalCode = profile.PostalCode,
                Country = profile.Country,
                AadhaarNumber = profile.AadhaarNumber,
                PANNumber = profile.PANNumber,
                ProfilePictureUrl = profile.ProfilePictureUrl,
                TimeZone = profile.TimeZone,
                LanguagePreference = profile.LanguagePreference,
                CreatedAtUtc = profile.CreatedAtUtc,
                UpdatedAtUtc = profile.UpdatedAtUtc
            };
        }


        public static UserProfile ToUserProfile(UpdateUserProfileRequest request)
        {
            return new UserProfile
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Gender = request.Gender,
                DateOfBirth = request.DateOfBirth,
                PhoneNumber = request.PhoneNumber,
                AlternatePhoneNumber = request.AlternatePhoneNumber,
                AddressLine1 = request.AddressLine1,
                AddressLine2 = request.AddressLine2,
                City = request.City,
                State = request.State,
                PostalCode = request.PostalCode,
                Country = request.Country,
                AadhaarNumber = request.AadhaarNumber,
                PANNumber = request.PANNumber,
                ProfilePictureUrl = request.ProfilePictureUrl,
                TimeZone = request.TimeZone,
                LanguagePreference = request.LanguagePreference,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };
        }

    }

}
