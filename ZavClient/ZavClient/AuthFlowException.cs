using System;

namespace ZavClient;

internal sealed class AuthFlowException : Exception
{
	public AuthFlowException(string message, Exception? inner = null)
		: base(message, inner)
	{
	}
}
