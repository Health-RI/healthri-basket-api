using healthri_basket_api.Config;

namespace healthri_basket_api.test.Config.Tests
{
    // Mutates process-wide environment variables, so keep these tests serial.
    [Collection("EnvironmentVariables")]
    public class OpenIdConfigurationTests : IDisposable
    {
        private static readonly string[] Names =
        [
            "OPENID_AUTHORITY", "OPENID_ISSUER", "OPENID_AUDIENCE", "OPENID_REQUIRE_HTTPS_METADATA"
        ];

        public OpenIdConfigurationTests()
        {
            Environment.SetEnvironmentVariable("OPENID_AUTHORITY", "https://idp.example.org/realms/r");
            Environment.SetEnvironmentVariable("OPENID_ISSUER", "https://idp.example.org/realms/r");
            Environment.SetEnvironmentVariable("OPENID_AUDIENCE", "basket-api");
            Environment.SetEnvironmentVariable("OPENID_REQUIRE_HTTPS_METADATA", null);
        }

        public void Dispose()
        {
            foreach (var name in Names)
                Environment.SetEnvironmentVariable(name, null);
            GC.SuppressFinalize(this);
        }

        [Fact]
        public void RequireHttpsMetadata_DefaultsToTrue_WhenUnset()
        {
            Assert.True(OpenIdConfiguration.LoadFromEnv().RequireHttpsMetadata);
        }

        [Theory]
        [InlineData("false", false)]
        [InlineData("False", false)]
        [InlineData("true", true)]
        public void RequireHttpsMetadata_ReadsEnvironmentVariable(string value, bool expected)
        {
            Environment.SetEnvironmentVariable("OPENID_REQUIRE_HTTPS_METADATA", value);

            Assert.Equal(expected, OpenIdConfiguration.LoadFromEnv().RequireHttpsMetadata);
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void RequireHttpsMetadata_BlankValue_KeepsSecureDefault(string value)
        {
            Environment.SetEnvironmentVariable("OPENID_REQUIRE_HTTPS_METADATA", value);

            Assert.True(OpenIdConfiguration.LoadFromEnv().RequireHttpsMetadata);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("no")]
        [InlineData("flase")]
        public void RequireHttpsMetadata_InvalidValue_Throws(string value)
        {
            Environment.SetEnvironmentVariable("OPENID_REQUIRE_HTTPS_METADATA", value);

            Assert.Throws<InvalidOperationException>(() => OpenIdConfiguration.LoadFromEnv());
        }
    }
}
