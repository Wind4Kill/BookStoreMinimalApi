
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Transactions;
using BookStoreMinimalApi.Application.Authorization.DTOs;
using BookStoreMinimalApi.Application.Exceptions;
using BookStoreMinimalApi.Application.Interfaces.Abstractions.Authorization;
using BookStoreMinimalApi.Application.Interfaces.Services;
using BookStoreMinimalApi.Application.Users.DTOs;
using BookStoreMinimalApi.Domain.Entities;
using BookStoreMinimalApi.Domain.Entities.User;
using BookStoreMinimalApi.Domain.Exceptions.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BookStoreMinimalApi.Data.Services
{
    public class UserService : IUserService
    {
        readonly ILogger<IUserService> _logger;
        readonly IHttpContextAccessor _httpContext;
        readonly ApplicationContext _dbContext;
        readonly UserManager<User> _userManager;
        readonly ITokenProvider _tokenProvider;

        public UserService(ILogger<IUserService> logger, IHttpContextAccessor httpContext, ApplicationContext dbContext, UserManager<User> userManager, ITokenProvider tokenProvider)
        {
            _logger = logger;
            _httpContext = httpContext;
            _dbContext = dbContext;
            _userManager = userManager;
            _tokenProvider = tokenProvider;
        }

        public async Task<GetTokensDTO> Login(UserLoginDTO userCredentials)
        {
            User? requestedUser = await _userManager.FindByEmailAsync(userCredentials.Email);
            var scopeValues = new Dictionary<string, object> { ["UserEmail"] = userCredentials.Email, ["UserLogin"] = requestedUser?.UserName ?? string.Empty };

            using (_logger.BeginScope(scopeValues))
            {
                _logger.LogInformation("User login started.");

                if (requestedUser is null)
                {
                    throw new UserNotFoundException("Requested user wasn't found.", scopeValues);
                }

                bool isPasswordValid = await _userManager.CheckPasswordAsync(requestedUser, userCredentials.Password);

                if (!isPasswordValid)
                {
                    throw new UserCredentialsValidationException("Provided user data is wrong.", scopeValues);
                }

                var claims = (await _userManager.GetClaimsAsync(requestedUser)).ToList();

                await _dbContext.Entry(requestedUser).Collection(u => u.RefreshTokens).LoadAsync();
                if (requestedUser.RefreshTokens is not null)
                {
                    _dbContext.RefreshTokens.RemoveRange(requestedUser.RefreshTokens);
                }

                string accessToken = _tokenProvider.GenerateAccessToken(requestedUser, claims);

                RefreshToken refreshToken = new RefreshToken()
                {
                    RefreshTokenId = Guid.NewGuid().ToString(),
                    ExpirationUtc = DateTime.UtcNow.AddDays(3),
                    Token = _tokenProvider.GenerateRefreshToken(),
                    User = requestedUser
                };

                _dbContext.RefreshTokens.Add(refreshToken);

                await _dbContext.SaveChangesAsync();

                GetTokensDTO tokens = new GetTokensDTO()
                {
                    AccessToken = accessToken,
                    RefreshToken = refreshToken.Token
                };
                _logger.LogInformation("User login succeed.");

                return tokens;
            }
        }

        public async Task RegisterUser(UserRegisterDTO userCredentials, CancellationToken cancellationToken)
        {
            User createdUser = new User(userCredentials.Login) { Email = userCredentials.Email };

            var scopeValues = new Dictionary<string, object>()
            {
                {"UserLogin", userCredentials.Login},
                {"UserEmail", userCredentials.Email }
            };

            using (_logger.BeginScope(scopeValues))
            {
                _logger.LogInformation("User registration started.");
                List<Claim> claims = new()
                {
                    new Claim("Role", "User")
                };

                var strategy = _dbContext.Database.CreateExecutionStrategy();

                await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

                    var result = await _userManager.CreateAsync(createdUser, userCredentials.Password);

                    if (!result.Succeeded)
                    {
                        string errorMessage = string.Join(", ", result.Errors.Select(e => e.Description));
                        throw new UserCredentialsValidationException(errorMessage, scopeValues);
                    }
                    await _userManager.AddClaimsAsync(createdUser, claims);

                    await transaction.CommitAsync(cancellationToken);

                    _logger.LogInformation("User registration succeed.");
                });
            }


        }

        public async Task AddReviewToUser(ClaimsPrincipal claims, Review review)
        {
            var scopeValues = new Dictionary<string, object>
            {
                ["UserId"] = claims.FindFirstValue("Sub")!
            };
            using (_logger.BeginScope(scopeValues))
            {
                _logger.LogInformation("Adding review to user initialized.");
                User? requestedUser = await _userManager.GetUserAsync(claims);
                if (requestedUser is null)
                {
                    _logger.LogWarning("Review to user adding operation failed.");
                    throw new EntityNotFoundException("User wasn't found.", scopeValues);
                }
                await _dbContext.Entry(requestedUser).Collection(ru => ru.Reviews).LoadAsync();
                requestedUser.Reviews.Add(review);
                _logger.LogInformation("Review added to user.");
            }
        }

        public async Task<GetTokensDTO> RefreshAccessToken(string token)
        {
            var scopeValues = new Dictionary<string, object> { ["UserId"] = _httpContext.HttpContext.User.FindFirstValue("Sub") };
            using (_logger.BeginScope(scopeValues))
            {
                _logger.LogInformation("Refresh token operation started.");
                RefreshToken? refreshToken = await _dbContext.RefreshTokens.Include(r => r.User).SingleOrDefaultAsync(r => r.Token == token);
                if (refreshToken is null || refreshToken.ExpirationUtc < DateTime.UtcNow)
                {
                    _logger.LogWarning("Refresh token operation failed.");
                    throw new InvalidOperationException("Token expired.");
                }

                if (!CheckUserId(refreshToken.UserId))
                {
                    _logger.LogError("Refresh token operation failed. Possibility of fraud is detected.");
                    throw new InvalidOperationException("Operation is not permitted.");
                }

                var claims = (await _userManager.GetClaimsAsync(refreshToken.User)).ToList();
                string accessToken = _tokenProvider.GenerateAccessToken(refreshToken.User, claims);
                refreshToken.Token = _tokenProvider.GenerateRefreshToken();
                refreshToken.ExpirationUtc = DateTime.UtcNow.AddDays(7);
                await _dbContext.SaveChangesAsync();

                GetTokensDTO tokens = new()
                {
                    AccessToken = accessToken,
                    RefreshToken = refreshToken.Token
                };

                _logger.LogInformation("Tokens have been refreshed successfully");

                return tokens;

            }

        }

        private bool CheckUserId(string userId)
        {
            bool isMatch = _httpContext!.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier) == userId;
            return isMatch;
        }
    }
}