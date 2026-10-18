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
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName?.Trim(),
                Gender = request.Gender?.Trim(),
                DateOfBirth = request.DateOfBirth,
                PhoneNumber = request.PhoneNumber?.Trim(),
                AlternatePhoneNumber = request.AlternatePhoneNumber?.Trim(),
                AddressLine1 = request.AddressLine1?.Trim(),
                AddressLine2 = request.AddressLine2?.Trim(),
                City = request.City?.Trim(),
                State = request.State?.Trim(),
                PostalCode = request.PostalCode?.Trim().ToUpperInvariant(),
                Country = request.Country?.Trim().ToUpperInvariant(),
                AadhaarNumber = request.AadhaarNumber?.Trim(),
                PANNumber = request.PANNumber?.Trim().ToUpperInvariant(),
                ProfilePictureUrl = request.ProfilePictureUrl,
                TimeZone = request.TimeZone,
                LanguagePreference = request.LanguagePreference,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };
        }

    }

}
