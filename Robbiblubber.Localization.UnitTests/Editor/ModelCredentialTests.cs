namespace Robbiblubber.Localization.UnitTests.Editor;

using System.Runtime.Versioning;

using NUnit.Framework;

using Robbiblubber.Spellbook;
using Robbiblubber.Util.LanguageModels;



/// <summary>Tests the editor's saved model credentials.</summary>
[SupportedOSPlatform("windows")]
[TestFixture]
public class ModelCredentialTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// tests                                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>A fresh read restores the key with or without a configuration password.</summary>
	/// <param name="password">Configuration password or null for Windows user protection.</param>
	[TestCase(null)]
	[TestCase("test-configuration-password")]
	public void ModelFile_RestoresAndRemovesApiKey(string? password)
	{
		string directory = Directory.CreateTempSubdirectory("led-model-").FullName;
		try
		{
			const string secret = "test-api-key-for-model-storage";
			string path = Path.Combine(directory, "led.models");
			ModelConfiguration model = new() { UseOllama = false, ApiModel = "test-model", ApiKey = secret };
			new ModelConfigurationFile(path, false).Save(model, password);

			ModelConfigurationFile saved = new(path, false);
			Assert.That(saved.IsPasswordProtected, Is.EqualTo(password != null));
			Assert.That(File.ReadAllText(path), Does.Not.Contain(secret));
			if(password == null)
			{
				DdnElement doc = Ddn.Open(path);
				Assert.That(doc["content/api/key-dpapi"].Value, Is.Not.Null.And.Not.Empty);
				Assert.That(doc["content/api/key"].Exists, Is.False);
			}
			ModelConfiguration loaded = saved.Read(password);
			Assert.That(loaded.ApiKey, Is.EqualTo(secret));
			Assert.That(loaded.ApiModel, Is.EqualTo(model.ApiModel));

			loaded.ApiKey = string.Empty;
			saved.Save(loaded, password);
			Assert.That(new ModelConfigurationFile(path, false).Read(password).ApiKey, Is.Empty);
		}
		finally { Directory.Delete(directory, true); }
	}
}
