using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ZavClient;

internal static class Program
{
	[STAThread]
	private static void Main()
	{
		ApplicationConfiguration.Initialize();
		Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
		Application.ThreadException += delegate(object _, ThreadExceptionEventArgs e)
		{
			string text = "the launcher logs folder";
			try
			{
				text = CrashLogManager.WriteLauncherFailure(e.Exception, "Windows Forms UI");
			}
			catch
			{
			}
			MessageBox.Show("Zav Client ran into a problem. Details were saved in " + text + ".", "Zav Client", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		};
		AppDomain.CurrentDomain.UnhandledException += delegate(object _, UnhandledExceptionEventArgs e)
		{
			if (e.ExceptionObject is Exception exception)
			{
				CrashLogManager.TryWriteLauncherFailure(exception, "Application domain");
			}
		};
		TaskScheduler.UnobservedTaskException += delegate(object? _, UnobservedTaskExceptionEventArgs e)
		{
			CrashLogManager.TryWriteLauncherFailure(e.Exception, "Background task");
			e.SetObserved();
		};
		Application.Run(new MainForm());
	}
}
