using Application.Common;
using Application.DTOs.MeDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Microsoft.AspNetCore.Http;

namespace Application.Services;

public class MeService(
    IUserRepository userRepository,
    IStudentRepository studentRepository,
    IInstructorProfileRepository instructorProfileRepository,
    IFileService fileService) : IMeService
{
    public async Task<Result<GetMeDto>> GetMeAsync(int currentUserId)
    {
        var user = await userRepository.GetByIdAsync(currentUserId);
        if (user == null)
            return Result<GetMeDto>.Fail("User not found", ErrorType.NotFound);

        var dto = new GetMeDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role,
            AvatarUrl = user.AvatarUrl,
            RegisteredAt = user.RegisteredAt
        };

        if (user.Role == Roles.Student)
        {
            var student = await studentRepository.GetByUserIdAsync(currentUserId);
            dto.Bio = student?.Bio;
            dto.DateOfBirth = student?.DateOfBirth;
        }
        else if (user.Role == Roles.Instructor)
        {
            var profile = await instructorProfileRepository.GetByUserIdAsync(currentUserId);
            dto.Bio = profile?.Bio;
            dto.Specialization = profile?.Specialization;
        }

        return Result<GetMeDto>.Ok(dto);
    }

    public async Task<Result<string>> UpdateMeAsync(int currentUserId, string currentUserRole, UpdateMeDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName))
            return Result<string>.Fail("FullName is required", ErrorType.Validation);

        var user = await userRepository.GetByIdAsync(currentUserId);
        if (user == null)
            return Result<string>.Fail("User not found", ErrorType.NotFound);

        user.FullName = dto.FullName;
        user.PhoneNumber = dto.PhoneNumber;
        await userRepository.UpdateAsync(user);

        if (currentUserRole == Roles.Student)
        {
            if (dto.DateOfBirth.HasValue && dto.DateOfBirth.Value > DateTime.UtcNow)
                return Result<string>.Fail("Date of birth cannot be in the future", ErrorType.Validation);

            var student = await studentRepository.GetByUserIdAsync(currentUserId);
            if (student != null)
            {
                student.Bio = dto.Bio;
                student.DateOfBirth = DateTimeHelper.EnsureUtc(dto.DateOfBirth);
                await studentRepository.UpdateAsync(student);
            }
        }
        else if (currentUserRole == Roles.Instructor)
        {
            var profile = await instructorProfileRepository.GetByUserIdAsync(currentUserId);
            if (profile == null)
            {
                await instructorProfileRepository.AddAsync(new InstructorProfile
                {
                    UserId = currentUserId,
                    Bio = dto.Bio,
                    Specialization = dto.Specialization
                });
            }
            else
            {
                profile.Bio = dto.Bio;
                profile.Specialization = dto.Specialization;
                await instructorProfileRepository.UpdateAsync(profile);
            }
        }

        return Result<string>.Ok("Profile updated successfully");
    }

    public async Task<Result<string>> UploadAvatarAsync(int currentUserId, IFormFile file)
    {
        var user = await userRepository.GetByIdAsync(currentUserId);
        if (user == null)
            return Result<string>.Fail("User not found", ErrorType.NotFound);

        if (file == null || file.Length == 0)
            return Result<string>.Fail("File is empty or not provided", ErrorType.Validation);

        try
        {
            var path = await fileService.UploadAvatarAsync(file, currentUserId);

            var oldAvatar = user.AvatarUrl;
            user.AvatarUrl = path;
            await userRepository.UpdateAsync(user);

            if (!string.IsNullOrWhiteSpace(oldAvatar))
                await fileService.DeleteFileAsync(oldAvatar);

            return Result<string>.Ok(path);
        }
        catch (ArgumentException ex)
        {
            return Result<string>.Fail(ex.Message, ErrorType.Validation);
        }
    }
}
