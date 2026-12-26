namespace Sayarty.Domain.Entities;

public sealed record ShowroomInfo(
    string Id,
    string NameAr,
    string NameEn,
    string GovernorateAr,
    string GovernorateEn,
    string DistrictAr,
    string DistrictEn,
    string PhoneNumber,
    bool IsVerified,
    double TrustScore // 0.0 - 1.0
);
