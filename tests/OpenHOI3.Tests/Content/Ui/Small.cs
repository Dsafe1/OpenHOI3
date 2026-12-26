using System;
using System.Threading;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>Work done on a thread with a small stack, a megabyte: the least any thread of the game's has.</summary>
internal static class Small
{
	public static T Stack<T>(Func<T> work)
	{
		T made = default!;
		Exception? failed = null;
		var thread = new Thread(() =>
		{
			try
			{
				made = work();
			}
			catch (Exception e)
			{
				failed = e;
			}
		}, 1024 * 1024);
		thread.Start();
		thread.Join();
		if (failed is not null)
		{
			throw new InvalidOperationException("the work on the small stack failed: " + failed.Message, failed);
		}
		return made;
	}
}
