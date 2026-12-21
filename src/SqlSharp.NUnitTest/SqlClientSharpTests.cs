using Microsoft.Data.SqlClient;

namespace AndreasReitberger.SQL.NUnitTest
{
    public class SqlClientSharpTests
    {
        [Test]
        public void DefaultConstructorCreatesUninitializedClient()
        {
            using SqlClientSharp client = new();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(client.IsInitialized, Is.False);
                Assert.That(client.ConnectionString, Is.Empty);
                Assert.That(client.UserId, Is.Empty);
                Assert.That(client.UserPassword, Is.Empty);
                Assert.That(client.Credentials, Is.Null);
                Assert.That(client.Connection, Is.Null);
            }
        }

        [Test]
        public void ConnectionStringConstructorInitializesClient()
        {
            const string connectionString = "Data Source=localhost;Initial Catalog=Sample";

            using SqlClientSharp client = new(connectionString);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(client.IsInitialized, Is.True);
                Assert.That(client.ConnectionString, Is.EqualTo(connectionString));
            }
        }

        [Test]
        public void EmptyConnectionStringConstructorLeavesClientUninitialized()
        {
            using SqlClientSharp client = new(string.Empty);

            Assert.That(client.IsInitialized, Is.False);
        }

        [Test]
        public void CredentialsConstructorStoresCredentials()
        {
            using SqlClientSharp client = new("Data Source=localhost", "test-user", "test-password");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(client.IsInitialized, Is.True);
                Assert.That(client.UserId, Is.EqualTo("test-user"));
                Assert.That(client.UserPassword, Is.EqualTo("test-password"));
                Assert.That(client.Credentials, Is.Not.Null);
                Assert.That(client.Credentials!.UserId, Is.EqualTo("test-user"));
                Assert.That(client.Credentials.Password.IsReadOnly(), Is.True);
            }
        }

        [Test]
        public void CredentialsConstructorDoesNotInitializeWithoutConnectionString()
        {
            using SqlClientSharp client = new(string.Empty, "test-user", "test-password");

            Assert.That(client.IsInitialized, Is.False);
        }

        [Test]
        public void BuilderConfiguresConnectionAndCredentials()
        {
            const string connectionString = "Data Source=localhost;Initial Catalog=Sample";
            SqlClientSharp.SqlClientConnectionBuilder builder = new();

            SqlClientSharp client = builder
                .WithConnectionString(connectionString)
                .WithCredentials("test-user", "test-password")
                .Build();

            using (client)
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(client.IsInitialized, Is.True);
                    Assert.That(client.ConnectionString, Is.EqualTo(connectionString));
                    Assert.That(client.UserId, Is.EqualTo("test-user"));
                    Assert.That(client.UserPassword, Is.EqualTo("test-password"));
                    Assert.That(client.Credentials, Is.Not.Null);
                }
                Assert.That(client.Credentials!.UserId, Is.EqualTo("test-user"));
            }
        }

        [Test]
        public void BuilderMarksEmptyConnectionStringAsUninitialized()
        {
            using SqlClientSharp client = new SqlClientSharp.SqlClientConnectionBuilder()
                .WithConnectionString(string.Empty)
                .Build();

            Assert.That(client.IsInitialized, Is.False);
        }

        [Test]
        public void DisposeCanBeCalledMoreThanOnce()
        {
            SqlClientSharp client = new()
            {
                Connection = new SqlConnection()
            };

            Assert.DoesNotThrow(() =>
            {
                client.Dispose();
                client.Dispose();
            });
            Assert.That(client.Connection, Is.Null);
        }
    }
}
