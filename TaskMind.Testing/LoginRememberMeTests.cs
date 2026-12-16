using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Models.locals;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Auths;

namespace TaskMind.Testing;

[TestClass]
public sealed class LoginRememberMeTests
{
    [TestMethod]
    public void Login_RestoresSavedCredentialsWhenRememberMeIsEnabled()
    {
        var directory = CreateTestDirectory();
        try
        {
            var settings = new LocalStorage<SettingLocalModel>("settings.json", directory);
            var savedAccount = new LocalStorage<AuthLocalModel>("auth.json", directory);
            settings.Save(new SettingLocalModel { RememberMe = true });
            savedAccount.Save(new AuthLocalModel
            {
                Email = "staff@taskmind.test",
                Password = "test-password"
            });

            var viewModel = new LoginViewModel(new AuthModel(), settings, savedAccount);

            Assert.IsTrue(viewModel.RememberMe);
            Assert.AreEqual("staff@taskmind.test", viewModel.Email);
            Assert.AreEqual("test-password", viewModel.Password);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Login_ClearsSavedCredentialsWhenRememberMeIsDisabled()
    {
        var directory = CreateTestDirectory();
        try
        {
            var settings = new LocalStorage<SettingLocalModel>("settings.json", directory);
            var savedAccount = new LocalStorage<AuthLocalModel>("auth.json", directory);
            settings.Save(new SettingLocalModel { RememberMe = false });
            savedAccount.Save(new AuthLocalModel
            {
                Email = "staff@taskmind.test",
                Password = "test-password"
            });

            var viewModel = new LoginViewModel(new AuthModel(), settings, savedAccount);

            Assert.IsFalse(viewModel.RememberMe);
            Assert.AreEqual(string.Empty, viewModel.Email);
            Assert.AreEqual(string.Empty, viewModel.Password);
            Assert.IsNull(savedAccount.Load());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateTestDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "TaskMind.LoginTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
