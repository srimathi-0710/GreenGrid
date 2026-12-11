using GreenGrid.Application.Common;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;
using GreenGrid.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GreenGrid.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IEmailService _emailService;

    public AuthService(
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IEmailService emailService)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _emailService = emailService;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await _unitOfWork.Users.Query()
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (exists)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var user = new AppUser
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            PhoneNumber = request.PhoneNumber.Trim(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = UserRole.Customer, // Never trust client-submitted roles
            IsActive = true
        };

        var customer = new Customer
        {
            User = user,
            Address = request.Address.Trim(),
            City = request.City.Trim(),
            State = request.State.Trim(),
            PostalCode = request.PostalCode.Trim(),
            PropertyType = string.IsNullOrWhiteSpace(request.PropertyType) ? "Residential" : request.PropertyType.Trim(),
            UtilityProvider = string.IsNullOrWhiteSpace(request.UtilityProvider) ? "GridPower" : request.UtilityProvider.Trim()
        };

        await _unitOfWork.Users.AddAsync(user, cancellationToken);
        await _unitOfWork.Customers.AddAsync(customer, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _emailService.QueueEmail(
            user.Email,
            "Welcome to GreenGrid Solar",
            $"<h2>Welcome, {user.FullName}!</h2><p>Your GreenGrid Solar customer account is ready. Submit your rooftop solar application anytime.</p>");

        var (token, expiresAt) = _jwtTokenGenerator.GenerateToken(user, customer.Id, null);
        return new AuthResponse
        {
            Token = token,
            ExpiresAtUtc = expiresAt,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            CustomerId = customer.Id,
            EngineerId = null
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _unitOfWork.Users.Query()
            .Include(u => u.Customer)
            .Include(u => u.Engineer)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user is null || !user.IsActive || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new ApiException("Invalid email or password.", 401);
        }

        var (token, expiresAt) = _jwtTokenGenerator.GenerateToken(user, user.Customer?.Id, user.Engineer?.Id);
        return new AuthResponse
        {
            Token = token,
            ExpiresAtUtc = expiresAt,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            CustomerId = user.Customer?.Id,
            EngineerId = user.Engineer?.Id
        };
    }

    public async Task<string> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _unitOfWork.Users.Query()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user is null)
        {
            // Do not leak user existence
            return "If an account with that email exists, reset instructions have been sent.";
        }

        var token = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        user.PasswordResetToken = token;
        user.PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1);
        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _emailService.QueueEmail(
            user.Email,
            "GreenGrid Solar — Password Reset Code",
            $"<p>Your password reset code is <strong>{token}</strong>. It expires in 1 hour.</p>");

        return "If an account with that email exists, reset instructions have been sent.";
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _unitOfWork.Users.Query()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken)
            ?? throw new BusinessValidationException("Invalid reset token or email.");

        if (string.IsNullOrWhiteSpace(user.PasswordResetToken) ||
            !string.Equals(user.PasswordResetToken, request.Token.Trim(), StringComparison.Ordinal) ||
            user.PasswordResetTokenExpiry is null ||
            user.PasswordResetTokenExpiry < DateTime.UtcNow)
        {
            throw new BusinessValidationException("Password reset token is invalid or expired.");
        }

        user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        user.PasswordResetToken = null;
        user.PasswordResetTokenExpiry = null;
        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.Query()
            .AsNoTracking()
            .Include(u => u.Customer)
            .Include(u => u.Engineer)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("User account not found.");

        return MapProfile(user);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.Query()
            .Include(u => u.Customer)
            .Include(u => u.Engineer)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("User account not found.");

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber.Trim();
        _unitOfWork.Users.Update(user);

        if (user.Customer is not null)
        {
            if (!string.IsNullOrWhiteSpace(request.Address)) user.Customer.Address = request.Address.Trim();
            if (!string.IsNullOrWhiteSpace(request.City)) user.Customer.City = request.City.Trim();
            if (!string.IsNullOrWhiteSpace(request.State)) user.Customer.State = request.State.Trim();
            if (!string.IsNullOrWhiteSpace(request.PostalCode)) user.Customer.PostalCode = request.PostalCode.Trim();
            if (!string.IsNullOrWhiteSpace(request.PropertyType)) user.Customer.PropertyType = request.PropertyType.Trim();
            if (!string.IsNullOrWhiteSpace(request.UtilityProvider)) user.Customer.UtilityProvider = request.UtilityProvider.Trim();
            _unitOfWork.Customers.Update(user.Customer);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapProfile(user);
    }

    private static UserProfileDto MapProfile(AppUser user) => new()
    {
        UserId = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        PhoneNumber = user.PhoneNumber,
        Role = user.Role,
        CustomerId = user.Customer?.Id,
        Address = user.Customer?.Address,
        City = user.Customer?.City,
        State = user.Customer?.State,
        PostalCode = user.Customer?.PostalCode,
        PropertyType = user.Customer?.PropertyType,
        UtilityProvider = user.Customer?.UtilityProvider,
        EngineerId = user.Engineer?.Id,
        EmployeeCode = user.Engineer?.EmployeeCode,
        LicenseNumber = user.Engineer?.LicenseNumber,
        Specialization = user.Engineer?.Specialization,
        ServiceLocation = user.Engineer?.ServiceLocation,
        IsAvailable = user.Engineer?.IsAvailable
    };
}
