using System;
using System.IO;

namespace VznBooster.Core.Cleaning;

public sealed record CleanEnvironment(string LocalAppData, string UserTemp, string WindowsDir, string CommonAppData = "", string RoamingAppData = "", string ProgramFilesX86 = "")
{
	public static CleanEnvironment FromSystem()
	{
		return new CleanEnvironment(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Path.GetTempPath(), Environment.GetFolderPath(Environment.SpecialFolder.Windows), Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
	}
}
