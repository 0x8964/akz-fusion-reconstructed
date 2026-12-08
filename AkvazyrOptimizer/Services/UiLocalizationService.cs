using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AkvazyrOptimizer.Services;

public static class UiLocalizationService
{
	private static readonly Dictionary<string, string> Ro;

	private static readonly Dictionary<string, string> En;

	public static void Apply(DependencyObject root, string language)
	{
		bool ro = language.Equals("ro", StringComparison.OrdinalIgnoreCase);
		Walk(root, ro);
	}

	private static void Walk(DependencyObject obj, bool ro)
	{
		Dictionary<string, string> dictionary = (ro ? Ro : En);
		if (!(obj is TextBlock textBlock))
		{
			if (obj is ContentControl contentControl)
			{
				ContentControl contentControl2 = contentControl;
				if (!(contentControl2.Content is string key) || !dictionary.TryGetValue(key, out var value))
				{
					if (obj is HeaderedContentControl headeredContentControl)
					{
						HeaderedContentControl headeredContentControl2 = headeredContentControl;
						if (headeredContentControl2.Header is string key2 && dictionary.TryGetValue(key2, out var value2))
						{
							headeredContentControl2.Header = value2;
						}
					}
				}
				else
				{
					contentControl2.Content = value;
				}
			}
		}
		else
		{
			TextBlock textBlock2 = textBlock;
			if (dictionary.TryGetValue(textBlock2.Text ?? "", out var value3))
			{
				textBlock2.Text = value3;
			}
		}
		int childrenCount = VisualTreeHelper.GetChildrenCount(obj);
		for (int i = 0; i < childrenCount; i++)
		{
			Walk(VisualTreeHelper.GetChild(obj, i), ro);
		}
	}

	static UiLocalizationService()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		dictionary["Startup Manager"] = "Manager Pornire";
		dictionary["Control Run keys, Startup folders and scheduled tasks without deleting the original entry."] = "Controleaza intrarile Run, folderele Startup si sarcinile programate fara a sterge intrarea originala.";
		dictionary["REFRESH"] = "REIMPROSPATEAZA";
		dictionary["CLEAR"] = "STERGE";
		dictionary["REMOVE"] = "ELIMINA";
		dictionary["RESCAN"] = "RESCANEAZA";
		dictionary["RESTORE FOCUS"] = "RESTAUREAZA FOCUS";
		dictionary["EXPORT"] = "EXPORTA";
		dictionary["IMPORT"] = "IMPORTA";
		dictionary["COPY"] = "COPIAZA";
		dictionary["Device Manager"] = "Manager dispozitive";
		dictionary["Event Viewer"] = "Vizualizator evenimente";
		dictionary["Power Options"] = "Optiuni alimentare";
		dictionary["Resource Monitor"] = "Monitor resurse";
		dictionary["Storage Settings"] = "Setari stocare";
		dictionary["Task Scheduler"] = "Planificator activitati";
		dictionary["Windows Services"] = "Servicii Windows";
		dictionary["Windows Update"] = "Actualizare Windows";
		dictionary["Network Connections"] = "Conexiuni retea";
		dictionary["Network Center"] = "Centru Retea";
		dictionary["ACTIVE ADAPTERS"] = "ADAPTOARE ACTIVE";
		dictionary["PING RESULT"] = "REZULTAT PING";
		dictionary["DNS AUTOMATIC"] = "DNS AUTOMAT";
		dictionary["DNS CLOUDFLARE"] = "DNS CLOUDFLARE";
		dictionary["DNS GOOGLE"] = "DNS GOOGLE";
		dictionary["Services Manager"] = "Manager Servicii";
		dictionary["Scanning Windows services..."] = "Se scaneaza serviciile Windows...";
		dictionary["Start, stop and control Windows service startup types. Critical services are protected by AKZ."] = "Porneste, opreste si controleaza tipul de pornire al serviciilor Windows. Serviciile critice sunt protejate de AKZ.";
		dictionary["Processes & Game Focus"] = "Procese & Focus Joc";
		dictionary["RAM USAGE"] = "UTILIZARE RAM";
		dictionary["CPU LOAD"] = "INCARCARE CPU";
		dictionary["AKZ Game Focus"] = "AKZ Focus Joc";
		dictionary["RESTORE FOCUS"] = "RESTAUREAZA FOCUS";
		dictionary["Inspect RAM usage, change process priority and focus resources on a selected game/app."] = "Vezi utilizarea RAM, schimba prioritatea proceselor si concentreaza resursele pe jocul/aplicatia selectata.";
		dictionary["Raises the selected target to High priority and lowers a small allow-list of background apps. It does not touch critical Windows processes."] = "Ridica tinta selectata la prioritate High si coboara cateva aplicatii de fundal permise. Nu atinge procesele critice Windows.";
		dictionary["Hardware Monitor + Health"] = "Monitor Hardware + Sanatate";
		dictionary["Live system status plus condition scoring, storage health and SSD/NVMe endurance when supported."] = "Stare live a sistemului, scor de conditie, sanatatea stocarii si anduranta SSD/NVMe cand este suportata.";
		dictionary["COMPONENT CONDITION"] = "STARE COMPONENTE";
		dictionary["SSD / HDD HEALTH + ENDURANCE"] = "SANATATE SSD / HDD + ANDURANTA";
		dictionary["Evidence-based score from Windows hardware/device errors. It is a condition/risk indicator, not a prediction of exact remaining years."] = "Scor bazat pe erori hardware/dispozitive Windows. Este un indicator de stare/risc, nu o predictie exacta a anilor ramasi.";
		dictionary["SSD/NVMe endurance is shown only when the controller exposes wear data. HDD uses health/risk telemetry instead of a fake life percentage."] = "Anduranta SSD/NVMe apare doar cand controllerul raporteaza uzura. Pentru HDD folosim telemetrie de sanatate/risc, nu un procent fals de viata.";
		dictionary["Profiles"] = "Profiluri";
		dictionary["AKZ Profiles"] = "Profiluri AKZ";
		dictionary["Apply whole tuning profiles or export/import the exact current tweak state as an .akzprofile file."] = "Aplica profiluri complete sau exporta/importa starea exacta a tweak-urilor intr-un fisier .akzprofile.";
		dictionary["Custom profile file"] = "Fisier profil personalizat";
		dictionary["Activity History"] = "Istoric Activitate";
		dictionary["Recent actions performed through AKZ. Stored locally in your Windows profile."] = "Actiuni recente efectuate prin AKZ. Sunt stocate local in profilul Windows.";
		dictionary["Privacy Controls"] = "Controale Confidentialitate";
		dictionary["Optional Windows privacy/suggestion controls. AKZ does not disable Defender, Windows Update or account security."] = "Controale optionale pentru confidentialitate si sugestii Windows. AKZ nu dezactiveaza Defender, Windows Update sau securitatea contului.";
		dictionary["AKZ Recommendations"] = "Recomandari AKZ";
		dictionary["Actionable checks based on your current AKZ state, startup load and cleanable cache."] = "Verificari actionabile bazate pe starea AKZ, incarcarea la pornire si cache-ul ce poate fi curatat.";
		dictionary["ADVANCED"] = "AVANSAT";
		dictionary["ADVANCED • ADMIN MAY BE REQUIRED"] = "AVANSAT • POATE NECESITA ADMIN";
		dictionary["EXPERT OVERRIDE"] = "FORTARE EXPERT";
		dictionary["UPDATE DISPONIBIL"] = "UPDATE DISPONIBIL";
		dictionary["VEZI UPDATE"] = "VEZI UPDATE";
		dictionary["NEW UPDATE"] = "UPDATE NOU";
		dictionary["READY"] = "GATA";
		dictionary["OFFLINE"] = "DECONECTAT";
		dictionary["ACTIVE"] = "ACTIV";
		dictionary["ENABLED"] = "ACTIVAT";
		dictionary["DISABLED"] = "DEZACTIVAT";
		dictionary["STARTUP APPS"] = "APLICATII PORNIRE";
		dictionary["SCHEDULED TASKS"] = "SARCINI PROGRAMATE";
		dictionary["Scanning startup entries..."] = "Se scaneaza intrarile de pornire...";
		dictionary["MICROSOFT / PROTECTED"] = "MICROSOFT / PROTEJAT";
		dictionary["APPLY PROFILE"] = "APLICA PROFIL";
		dictionary["RESTORE"] = "RESTAUREAZA";
		dictionary["SAFE / RECOMMENDED"] = "SIGUR / RECOMANDAT";
		dictionary["GAMING"] = "GAMING";
		dictionary["LOW LATENCY"] = "LATENTA REDUSA";
		dictionary["COMPETITIVE"] = "COMPETITIV";
		dictionary["STREAMING"] = "STREAMING";
		dictionary["PRIVACY"] = "CONFIDENTIALITATE";
		dictionary["WINDOWS / BALANCED"] = "WINDOWS / ECHILIBRAT";
		dictionary["APPLY XTREME FPS"] = "APLICA XTREME FPS";
		dictionary["APPLY XTREME+ FPS"] = "APLICA XTREME+ FPS";
		dictionary["XTREME keeps Windows security features intact. It does not disable Defender, Windows Update, VBS/Memory Integrity, HPET or use unsupported timer/BCD tricks."] = "XTREME pastreaza functiile de securitate Windows active. Nu dezactiveaza Defender, Windows Update, VBS/Memory Integrity, HPET si nu foloseste trucuri BCD/timer nesuportate.";
		dictionary["Game Focus Mode"] = "Mod Focus Joc";
		dictionary["PROCESS NAME"] = "NUME PROCES";
		dictionary["ENABLE AUTO FOCUS"] = "ACTIVEAZA AUTO FOCUS";
		dictionary["DISABLE AUTO FOCUS"] = "DEZACTIVEAZA AUTO FOCUS";
		dictionary["Boot Analyzer"] = "Analizor Pornire";
		dictionary["LAST BOOT"] = "ULTIMA PORNIRE";
		dictionary["BOOT QUALITY"] = "CALITATE PORNIRE";
		dictionary["SLOW APPS"] = "APLICATII LENTE";
		dictionary["Undo Last Session"] = "Anuleaza Ultima Sesiune";
		dictionary["UNDO LAST SESSION"] = "ANULEAZA ULTIMA SESIUNE";
		dictionary["UNDO ALL AKZ CHANGES"] = "ANULEAZA TOATE MODIFICARILE AKZ";
		dictionary["Optimization Timeline"] = "Cronologie Optimizare";
		dictionary["Last optimization"] = "Ultima optimizare";
		dictionary["BEFORE"] = "INAINTE";
		dictionary["AFTER"] = "DUPA";
		dictionary["ANALYZE"] = "ANALIZEAZA";
		dictionary["REFRESH NOW"] = "REIMPROSPATEAZA ACUM";
		dictionary["CONT WEB"] = "CONT WEB";
		dictionary["SHOP"] = "MAGAZIN";
		dictionary["Adapter status, ping test, DNS presets and Windows network repair controls."] = "Stare adaptoare, test ping, presetari DNS si controale de reparare a retelei Windows.";
		dictionary["Export your current ON/OFF tweak state and import it later or on another PC."] = "Exporta starea curenta ON/OFF a tweak-urilor si import-o ulterior sau pe alt PC.";
		dictionary["These switches are reversible when AKZ has a registry backup. Advanced policy-based options are visible only when Advanced Mode is enabled in Settings."] = "Aceste comutatoare sunt reversibile cand AKZ are backup de registry. Optiunile Advanced bazate pe politici apar doar cand Modul Avansat este activat in Setari.";
		dictionary["TOTAL CLEANABLE"] = "TOTAL DE CURATAT";
		dictionary["TOTAL"] = "TOTAL";
		dictionary["SYSTEM DRIVE"] = "DISC SISTEM";
		dictionary["POWER PLAN"] = "PROFIL ENERGIE";
		dictionary["UPTIME"] = "TIMP PORNIT";
		dictionary["SECURE BOOT"] = "PORNIRE SIGURA";
		dictionary["MOTHERBOARD / BIOS"] = "PLACA DE BAZA / BIOS";
		dictionary["SERVER CHECK"] = "VERIFICARE SERVER";
		dictionary["PING"] = "PING";
		dictionary["XTREME+ keeps Windows Security, Windows Update and VBS/Memory Integrity enabled."] = "XTREME+ pastreaza Windows Security, Windows Update si VBS/Memory Integrity active.";
		dictionary["ENGLISH"] = "ENGLEZA";
		dictionary["ROMANA"] = "ROMANA";
		dictionary["CONTROL CENTER"] = "CENTRU CONTROL";
		Ro = dictionary;
		En = Ro.GroupBy((KeyValuePair<string, string> x) => x.Value, StringComparer.Ordinal).ToDictionary((IGrouping<string, KeyValuePair<string, string>> x) => x.Key, (IGrouping<string, KeyValuePair<string, string>> x) => x.First().Key, StringComparer.Ordinal);
	}
}
