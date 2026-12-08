using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace AkvazyrOptimizer.Services;

public static class AkzDialogService
{
	public static AkzDialogResult Show(string title, string message, string primaryText = "OK", string? secondaryText = null, bool danger = false, Window? owner = null)
	{
		AkzDialogResult result = AkzDialogResult.None;
		Window dialog = new Window
		{
			Title = title,
			Width = 520.0,
			SizeToContent = SizeToContent.Height,
			WindowStartupLocation = ((owner == null) ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner),
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			Background = Brushes.Transparent,
			AllowsTransparency = true,
			ShowInTaskbar = false,
			Topmost = false,
			Owner = owner
		};
		Color color = (danger ? Color.FromRgb(239, 68, 68) : Color.FromRgb(168, 85, 247));
		SolidColorBrush solidColorBrush = new SolidColorBrush(color);
		Border border = new Border
		{
			Background = new SolidColorBrush(Color.FromRgb(8, 7, 13)),
			BorderBrush = new SolidColorBrush(Color.FromRgb(92, 45, 145)),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(18.0),
			Padding = new Thickness(24.0)
		};
		StackPanel stackPanel = new StackPanel();
		Grid grid = new Grid();
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		Border element = new Border
		{
			Width = 38.0,
			Height = 38.0,
			CornerRadius = new CornerRadius(10.0),
			Background = new SolidColorBrush(Color.FromArgb(38, color.R, color.G, color.B)),
			BorderBrush = solidColorBrush,
			BorderThickness = new Thickness(1.0),
			Child = new TextBlock
			{
				Text = (danger ? "!" : "AKZ"),
				Foreground = solidColorBrush,
				FontWeight = FontWeights.Bold,
				FontSize = (danger ? 20 : 12),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			}
		};
		grid.Children.Add(element);
		StackPanel stackPanel2 = new StackPanel
		{
			Margin = new Thickness(14.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel2.Children.Add(new TextBlock
		{
			Text = title,
			Foreground = Brushes.White,
			FontSize = 20.0,
			FontWeight = FontWeights.Bold
		});
		stackPanel2.Children.Add(new TextBlock
		{
			Text = "AKVAZYR SYSTEMS",
			Foreground = new SolidColorBrush(Color.FromRgb(176, 140, 230)),
			FontSize = 10.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 3.0, 0.0, 0.0)
		});
		Grid.SetColumn(stackPanel2, 1);
		grid.Children.Add(stackPanel2);
		stackPanel.Children.Add(grid);
		stackPanel.Children.Add(new TextBlock
		{
			Text = message,
			Foreground = new SolidColorBrush(Color.FromRgb(218, 211, 230)),
			FontSize = 13.0,
			TextWrapping = TextWrapping.Wrap,
			LineHeight = 21.0,
			Margin = new Thickness(0.0, 20.0, 0.0, 22.0)
		});
		Grid grid2 = new Grid
		{
			HorizontalAlignment = HorizontalAlignment.Right
		};
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		if (!string.IsNullOrWhiteSpace(secondaryText))
		{
			Button button = CreateButton(secondaryText, primary: false, solidColorBrush);
			button.Click += (object _, RoutedEventArgs _) =>
			{
				result = AkzDialogResult.Secondary;
				dialog.Close();
			};
			grid2.Children.Add(button);
		}
		Button button2 = CreateButton(primaryText, primary: true, solidColorBrush);
		button2.Margin = new Thickness((!string.IsNullOrWhiteSpace(secondaryText)) ? 10 : 0, 0.0, 0.0, 0.0);
		button2.Click += (object _, RoutedEventArgs _) =>
		{
			result = AkzDialogResult.Primary;
			dialog.Close();
		};
		Grid.SetColumn(button2, 1);
		grid2.Children.Add(button2);
		stackPanel.Children.Add(grid2);
		border.Child = stackPanel;
		dialog.Content = border;
		dialog.ShowDialog();
		return result;
	}

	public static void ShowApplyResult(string title, int success, int failed, bool requiresRestart, bool ro, Window? owner = null)
	{
		string text = (ro ? $"Optimizarea AKZ a fost aplicata.\n\nReusite: {success}\nEsuate: {failed}" : $"AKZ optimization was applied.\n\nSuccessful: {success}\nFailed: {failed}");
		if (requiresRestart)
		{
			text += (ro ? "\n\nPentru ca toate modificarile sa aiba efect complet, este recomandat un restart." : "\n\nA restart is recommended so every change can take full effect.");
			if (Show(title, text, ro ? "RESTART ACUM" : "RESTART NOW", ro ? "MAI TARZIU" : "LATER", failed > 0, owner) == AkzDialogResult.Primary)
			{
				RestartNow();
			}
		}
		else
		{
			Show(title, text, "OK", null, failed > 0, owner);
		}
	}

	public static void RestartNow()
	{
		try
		{
			Process.Start(new ProcessStartInfo
			{
				FileName = "shutdown.exe",
				Arguments = "/r /t 0",
				UseShellExecute = false,
				CreateNoWindow = true
			});
		}
		catch
		{
		}
	}

	private static Button CreateButton(string text, bool primary, Brush accent)
	{
		Button button = new Button
		{
			Content = text,
			MinWidth = 126.0,
			Height = 40.0,
			Padding = new Thickness(16.0, 0.0, 16.0, 0.0),
			FontWeight = FontWeights.SemiBold,
			Cursor = Cursors.Hand
		};
		if (Application.Current.TryFindResource(primary ? "PrimaryButton" : "SecondaryButton") is Style style)
		{
			button.Style = style;
		}
		else
		{
			button.Foreground = Brushes.White;
			button.Background = (primary ? accent : new SolidColorBrush(Color.FromRgb(28, 22, 40)));
			button.BorderBrush = (primary ? accent : new SolidColorBrush(Color.FromRgb(80, 55, 112)));
			button.BorderThickness = new Thickness(1.0);
		}
		return button;
	}
}
