using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BookStoreMinimalApi.Domain.Exceptions
{
    public class BaseException:Exception
    {
        public Dictionary<string, object> ScopeValues { get; set; }

        public BaseException(string message, Dictionary<string, object> scopeValues) : base(message)
        {
            ScopeValues = scopeValues;
        }

        public BaseException(string message, Exception? innerException, Dictionary<string, object> scopeValues) : base(message, innerException)
        {
            ScopeValues = scopeValues;
        }

    }
}