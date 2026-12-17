using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BookStoreMinimalApi.Domain.Exceptions.Users
{
    public class UserCredentialsValidationException:BaseException
    {
        public UserCredentialsValidationException (string message, object? scope):base(message, scope){}
    }
}