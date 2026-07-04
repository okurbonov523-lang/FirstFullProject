using Application.Common;
using Application.DTOs.PaymentDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class PaymentService(
    IPaymentRepository paymentRepository,
    IStudentRepository studentRepository) : IPaymentService
{
    public async Task<PagedResult<GetPaymentDto>> GetFilteredAsync(PaymentFilterDto filter)
    {
        var query = await paymentRepository.GetAllAsync();
        query = ApplyFilter(query, filter);

        var totalCount = await query.CountAsync();

        var payments = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(MapProjection())
            .ToListAsync();

        return PagedResult<GetPaymentDto>.Ok(payments, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<PagedResult<GetPaymentDto>> GetMyAsync(int currentUserId, PaymentFilterDto filter)
    {
        var student = await studentRepository.GetByUserIdAsync(currentUserId);
        if (student == null)
            return PagedResult<GetPaymentDto>.Ok([], 0, filter.Page, filter.PageSize);

        filter.StudentId = student.Id;
        return await GetFilteredAsync(filter);
    }

    public async Task<Result<GetPaymentDto?>> GetByIdAsync(int id)
    {
        var payment = await paymentRepository.GetByIdAsync(id);
        if (payment == null)
            return Result<GetPaymentDto?>.Fail("Payment not found", ErrorType.NotFound);

        return Result<GetPaymentDto?>.Ok(MapToDto(payment));
    }

    public async Task<Result<string>> CreateAsync(CreatePaymentDto dto)
    {
        if (dto.StudentId <= 0)
            return Result<string>.Fail("StudentId is required", ErrorType.Validation);

        if (dto.CourseId <= 0)
            return Result<string>.Fail("CourseId is required", ErrorType.Validation);

        if (dto.Amount <= 0)
            return Result<string>.Fail("Amount must be positive", ErrorType.Validation);

        var payment = new Payment
        {
            StudentId = dto.StudentId,
            CourseId = dto.CourseId,
            Amount = dto.Amount,
            Currency = string.IsNullOrWhiteSpace(dto.Currency) ? "USD" : dto.Currency,
            Method = dto.Method,
            Status = PaymentStatus.Pending
        };

        await paymentRepository.AddAsync(payment);
        return Result<string>.Ok("Payment created successfully");
    }

    public async Task<Result<string>> UpdateStatusAsync(int id, UpdatePaymentStatusDto dto)
    {
        if (!Enum.TryParse<PaymentStatus>(dto.Status, out var status))
            return Result<string>.Fail("Invalid payment status", ErrorType.Validation);

        var existing = await paymentRepository.GetByIdAsync(id);
        if (existing == null)
            return Result<string>.Fail("Payment not found", ErrorType.NotFound);

        existing.Status = status;
        if (status == PaymentStatus.Paid && existing.PaidAt == null)
            existing.PaidAt = DateTime.UtcNow;

        await paymentRepository.UpdateAsync(existing);
        return Result<string>.Ok("Payment status updated successfully");
    }

    public async Task<Result<string>> DeleteAsync(int id)
    {
        var existing = await paymentRepository.GetByIdAsync(id);
        if (existing == null)
            return Result<string>.Fail("Payment not found", ErrorType.NotFound);

        await paymentRepository.DeleteAsync(existing);
        return Result<string>.Ok("Payment deleted successfully");
    }

    private static IQueryable<Payment> ApplyFilter(IQueryable<Payment> query, PaymentFilterDto filter)
    {
        if (filter.StudentId.HasValue)
            query = query.Where(p => p.StudentId == filter.StudentId.Value);

        if (filter.CourseId.HasValue)
            query = query.Where(p => p.CourseId == filter.CourseId.Value);

        if (!string.IsNullOrWhiteSpace(filter.Status))
            query = query.Where(p => p.Status.ToString() == filter.Status);

        return query;
    }

    private static System.Linq.Expressions.Expression<Func<Payment, GetPaymentDto>> MapProjection() => p => new GetPaymentDto
    {
        Id = p.Id,
        StudentId = p.StudentId,
        StudentName = p.Student.User.FullName,
        CourseId = p.CourseId,
        CourseTitle = p.Course.Title,
        Amount = p.Amount,
        Currency = p.Currency,
        Status = p.Status.ToString(),
        Method = p.Method,
        PaidAt = p.PaidAt,
        CreatedAt = p.CreatedAt
    };

    private static GetPaymentDto MapToDto(Payment p) => new()
    {
        Id = p.Id,
        StudentId = p.StudentId,
        StudentName = p.Student.User.FullName,
        CourseId = p.CourseId,
        CourseTitle = p.Course.Title,
        Amount = p.Amount,
        Currency = p.Currency,
        Status = p.Status.ToString(),
        Method = p.Method,
        PaidAt = p.PaidAt,
        CreatedAt = p.CreatedAt
    };
}
