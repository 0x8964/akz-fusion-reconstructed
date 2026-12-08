using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using AkvazyrOptimizer.Services;
using Velopack;

namespace AkvazyrOptimizer;

public partial class App : Application
{
	[CompilerGenerated]
	private static class _003C_003EO
	{
		public static DispatcherUnhandledExceptionEventHandler _003C0_003E__App_DispatcherUnhandledException;
	}

	private static readonly object ErrorPopupSync = new object();

	private static string _lastErrorSignature = "";

	private static DateTimeOffset _lastErrorPopupAt = DateTimeOffset.MinValue;

	private static bool _errorPopupOpen;

	[STAThread]
	private static void Main(string[] args)
	{
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Expected Obj, but got Unknown
		VelopackApp.Build().Run();
		AppDomain.CurrentDomain.UnhandledException += (object _, UnhandledExceptionEventArgs e) =>
		{
			if (e.ExceptionObject is Exception ex)
			{
				AppDiagnostics.Log("Unhandled AppDomain exception", ex);
			}
		};
		TaskScheduler.UnobservedTaskException += (object? _, UnobservedTaskExceptionEventArgs e) =>
		{
			AppDiagnostics.Log("Unobserved task exception", e.Exception);
			e.SetObserved();
		};
		App app = new App();
		DispatcherUnhandledExceptionEventHandler val = _003C_003EO._003C0_003E__App_DispatcherUnhandledException;
		if (val == null)
		{
			DispatcherUnhandledExceptionEventHandler val2 = App_DispatcherUnhandledException;
			_003C_003EO._003C0_003E__App_DispatcherUnhandledException = val2;
			val = val2;
		}
		app.DispatcherUnhandledException += val;
		app.InitializeComponent();
		app.Run();
	}

	private static void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
	{
		AppDiagnostics.Log("Unhandled WPF dispatcher exception", e.Exception);
		e.Handled = true;
		try
		{
			string text = e.Exception.GetType().FullName + "|" + e.Exception.Message;
			bool flag2;
			lock (ErrorPopupSync)
			{
				DateTimeOffset now = DateTimeOffset.Now;
				bool flag = text == _lastErrorSignature && now - _lastErrorPopupAt < TimeSpan.FromSeconds(8L);
				flag2 = !_errorPopupOpen && !flag;
				if (flag2)
				{
					_errorPopupOpen = true;
					_lastErrorSignature = text;
					_lastErrorPopupAt = now;
				}
			}
			if (flag2)
			{
				string name = e.Exception.GetType().Name;
				string value = (string.IsNullOrWhiteSpace(e.Exception.Message) ? "Fără mesaj." : e.Exception.Message);
				string value2 = (string.IsNullOrWhiteSpace(e.Exception.Source) ? "necunoscut" : e.Exception.Source);
				MessageBox.Show($"AKZ a prins o eroare și a împiedicat închiderea aplicației.\n\nTIP: {name}\nMESAJ: {value}\nSURSA: {value2}\n\nLog complet:\n{AppDiagnostics.LogPath}", "AKZ Fusion • Error Guard", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			}
		}
		catch
		{
		}
		finally
		{
			lock (ErrorPopupSync)
			{
				_errorPopupOpen = false;
			}
		}
	}
}
