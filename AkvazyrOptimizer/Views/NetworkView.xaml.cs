using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;

namespace AkvazyrOptimizer.Views;

public partial class NetworkView : UserControl, IComponentConnector
{
	private readonly NetworkService _service;

	private readonly ActivityService _activity;

	public NetworkView(NetworkService service, ActivityService activity)
	{
		InitializeComponent();
		_service = service;
		_activity = activity;
		Loaded += (object _, RoutedEventArgs _) =>
		{
			Refresh();
		};
	}

	private void Refresh()
	{
		AdaptersPanel.Children.Clear();
		foreach (NetworkAdapterInfo adapter in _service.GetAdapters())
		{
			Border border = new Border
			{
				Style = (Style)FindResource("CardStyle"),
				Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
			};
			StackPanel stackPanel = new StackPanel();
			stackPanel.Children.Add(new TextBlock
			{
				Text = adapter.Name,
				FontSize = 16.0,
				FontWeight = FontWeights.SemiBold
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = $"{adapter.Description} • {adapter.Type} • {adapter.Speed}",
				Foreground = (Brush)FindResource("MutedBrush"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = "IPv4: " + adapter.Ip + "    DNS: " + adapter.Dns,
				Foreground = (Brush)FindResource("PurpleSoftBrush"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
			});
			border.Child = stackPanel;
			AdaptersPanel.Children.Add(border);
		}
		MtuText.Text = _service.GetMtuText();
	}

	private async void Ping_Click(object s, RoutedEventArgs e)
	{
		PingText.Text = "Testing...";
		(bool, long, string) tuple = await _service.PingAsync(HostBox.Text.Trim());
		PingText.Text = (tuple.Item1 ? $"{tuple.Item2} ms" : tuple.Item3);
		_activity.Log("Network", "Ping", HostBox.Text + ": " + tuple.Item3, tuple.Item1);
	}

	private void SetDns(string p)
	{
		(bool, string) tuple = _service.SetDns(p);
		_activity.Log("Network", "DNS", p + ": " + tuple.Item2, tuple.Item1);
		MessageBox.Show(tuple.Item2, "AKZ Network", MessageBoxButton.OK, tuple.Item1 ? MessageBoxImage.Asterisk : MessageBoxImage.Exclamation);
	}

	private void DnsAuto_Click(object s, RoutedEventArgs e)
	{
		SetDns("auto");
	}

	private void DnsCloudflare_Click(object s, RoutedEventArgs e)
	{
		SetDns("cloudflare");
	}

	private void DnsGoogle_Click(object s, RoutedEventArgs e)
	{
		SetDns("google");
	}

	private void Refresh_Click(object s, RoutedEventArgs e)
	{
		Refresh();
	}
}
