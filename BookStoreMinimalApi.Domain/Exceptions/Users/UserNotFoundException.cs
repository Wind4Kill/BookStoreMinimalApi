using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BookStoreMinimalApi.Domain.Exceptions.Users
{
    public class UserNotFoundException : BaseException
    {
        public UserNotFoundException(string message, Dictionary<string, object> scopeValues):base(message, scopeValues){}
    }
}