using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using PWFAuth;

namespace VznBooster.Desktop.Services;

public sealed class LicenseService : IDisposable
{
	private readonly string _keyFile;

	public PwfClient Client { get; }

	public LicenseService(string baseDir)
	{
		_keyFile = Path.Combine(baseDir, "license.dat");
		string text = typeof(LicenseService).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault((AssemblyMetadataAttribute a) => a.Key == "PwfAppSecret")?.Value;
		if (string.IsNullOrWhiteSpace(text))
		{
			text = Environment.GetEnvironmentVariable("PWF_APP_SECRET");
		}
		if (string.IsNullOrWhiteSpace(text))
		{
			throw new InvalidOperationException("App Secret do PWF Auth não configurado neste build.");
		}
		Client = new PwfClient(text);
	}

	public async Task<(bool Ok, string Message)> LoginAsync(string key, Func<string, bool> confirmMove)
	{
		PwfResponse pwfResponse = await Client.LoginAsync(key);
		if (!pwfResponse.Success && (pwfResponse.ErrorCode == "HWID_MISMATCH" || pwfResponse.ErrorCode == "DEVICE_LIMIT") && confirmMove(pwfResponse.Message ?? "Não foi possível identificar o motivo. Deseja mover a licença para este PC?"))
		{
			PwfResponse pwfResponse2 = await Client.ResetHardwareIdAsync(key, "Trocou de PC");
			if (!pwfResponse2.Success)
			{
				return (Ok: false, Message: pwfResponse2.Message ?? "Não foi possível transferir a licença.");
			}
			pwfResponse = await Client.LoginAsync(key);
		}
		if (!pwfResponse.Success)
		{
			return (Ok: false, Message: pwfResponse.Message ?? "Não foi possível validar a licença.");
		}
		SaveKey(key);
		Client.StartHeartbeat();
		return (Ok: true, Message: pwfResponse.Message ?? "Licença ativada com sucesso.");
	}

	public string? LoadSavedKey()
	{
		try
		{
			if (!File.Exists(_keyFile))
			{
				return null;
			}
			byte[] bytes = ProtectedData.Unprotect(File.ReadAllBytes(_keyFile), null, DataProtectionScope.CurrentUser);
			return Encoding.UTF8.GetString(bytes);
		}
		catch
		{
			return null;
		}
	}

	private void SaveKey(string key)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(_keyFile));
		byte[] bytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(key), null, DataProtectionScope.CurrentUser);
		File.WriteAllBytes(_keyFile, bytes);
	}

	public void Dispose()
	{
		Client.Dispose();
	}
}
