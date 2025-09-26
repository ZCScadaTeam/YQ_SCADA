using HslCommunication;
using ZC;

namespace DiskSortMachine.APP.Extensions;

public static class ResultExtensions
{
	public static void Unwarp(this OperateResult result, string? message = null)
	{
		if (result.IsSuccess)
			return;
		throw new ResultException(null, result, message == null
			? result.Message
			: $"{message} {result.Message}");
	}
}