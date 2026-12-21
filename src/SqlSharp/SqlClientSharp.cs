using AndreasReitberger.Shared.Core.Utilities;
using AndreasReitberger.SQL.Events;
using AndreasReitberger.SQL.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace AndreasReitberger.SQL
{
    public partial class SqlClientSharp : ObservableObject, ISqlClientSharp
    {
        #region Properties
        [ObservableProperty]
        public partial bool IsInitialized { get; set; }

        [ObservableProperty]
        public partial string ConnectionString { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string UserId { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string UserPassword { get; set; } = string.Empty;

        [ObservableProperty]
        public partial SqlCredential? Credentials { get; set; }

        [ObservableProperty]
        public partial SqlConnection? Connection { get; set; }
        #endregion

        #region Ctor
        public SqlClientSharp() { }
        public SqlClientSharp(string connectionString) : this()
        {
            ConnectionString = connectionString;
            IsInitialized = !string.IsNullOrWhiteSpace(connectionString);
        }
        public SqlClientSharp(string connectionString, string username, string password) : this(connectionString)
        {
            Credentials = new SqlCredential(username, SecureStringHelper.ConvertToSecureString(password));

            UserId = username;
            UserPassword = password;
        }
        #endregion

        #region Events

        public event EventHandler? Error;
        protected virtual void OnError()
        {
            Error?.Invoke(this, EventArgs.Empty);
        }
        protected virtual void OnError(ErrorEventArgs e)
        {
            Error?.Invoke(this, e);
        }
        protected virtual void OnError(UnhandledExceptionEventArgs e)
        {
            Error?.Invoke(this, e);
        }
        public event EventHandler<DatabaseQueryResultEventArgs>? DatabaseQueryCompleted;
        protected virtual void OnDatabaseQueryCompleted(DatabaseQueryResultEventArgs e)
        {
            DatabaseQueryCompleted?.Invoke(this, e);
        }
        #endregion
       
        #region Methods

        public async Task<double> ExecuteCommandAsync(string queryString)
        {
            Stopwatch timer = Stopwatch.StartNew();
            using (Connection = new(ConnectionString))
            {
                using SqlCommand cmd = new(queryString, Connection);
                await cmd.Connection.OpenAsync().ConfigureAwait(false);
                await cmd.ExecuteNonQueryAsync().ConfigureAwait(false);
            }
            TimeSpan timeTaken = timer.Elapsed;
            OnDatabaseQueryCompleted(new DatabaseQueryResultEventArgs()
            {
                SqlCommand = queryString,
                Duration = timeTaken
            });
#if DEBUG
            Console.WriteLine($"{nameof(ExecuteCommandAsync)} took {timeTaken} to run");
#endif
            return timeTaken.TotalMilliseconds;
        }

        public double ExecuteCommand(string queryString)
        {
            Stopwatch timer = Stopwatch.StartNew();
            using (Connection = new(ConnectionString))
            {
                using SqlCommand cmd = new(queryString, Connection);
                cmd.Connection.Open();
                cmd.ExecuteNonQuery();
            }
            TimeSpan timeTaken = timer.Elapsed;
            OnDatabaseQueryCompleted(new DatabaseQueryResultEventArgs()
            {
                SqlCommand = queryString,
                Duration = timeTaken
            });
#if DEBUG
            Console.WriteLine($"{nameof(ExecuteCommand)} took {timeTaken} to run");
#endif
            return timeTaken.TotalMilliseconds;
        }

        public long ExecuteScalarCommand(string queryString)
        {
            Stopwatch timer = Stopwatch.StartNew();
            long id;
            using (Connection = new(ConnectionString))
            {
                using SqlCommand cmd = new(queryString, Connection);
                cmd.Connection.Open();
                object? result = cmd.ExecuteScalar();
                id = result is null || result is DBNull ? -1 : Convert.ToInt64(result);
            }
            TimeSpan timeTaken = timer.Elapsed;
            OnDatabaseQueryCompleted(new DatabaseQueryResultEventArgs()
            {
                SqlCommand = queryString,
                Duration = timeTaken
            });
#if DEBUG
            Console.WriteLine($"{nameof(ExecuteScalarCommand)} took {timeTaken} to run");
#endif
            return id;
        }

        public async Task<long> ExecuteScalarCommandAsync(string queryString)
        {
            Stopwatch timer = Stopwatch.StartNew();
            long id;
            using (Connection = new(ConnectionString))
            {
                using SqlCommand cmd = new(queryString, Connection);
                await cmd.Connection.OpenAsync().ConfigureAwait(false);
                object? res = await cmd.ExecuteScalarAsync().ConfigureAwait(false);
                id = res is null || res is DBNull ? -1 : Convert.ToInt64(res);
            }
            TimeSpan timeTaken = timer.Elapsed;
            OnDatabaseQueryCompleted(new DatabaseQueryResultEventArgs()
            {
                SqlCommand = queryString,
                Duration = timeTaken
            });
#if DEBUG
            Console.WriteLine($"{nameof(ExecuteScalarCommandAsync)} took {timeTaken} to run");
#endif
            return id;
        }

        public DataTable QueryCommand(string tableName, string filter = "")
        {
            return string.IsNullOrEmpty(filter)
                ? QueryCommand($"SELECT * FROM {tableName}")
                : QueryCommand($"SELECT * FROM {tableName} WHERE {filter}");
        }

        public async Task<DataTable> QueryCommandAsync(string tableName, string filter = "")
        {
            return string.IsNullOrEmpty(filter)
                ? await QueryCommandAsync($"SELECT * FROM {tableName}").ConfigureAwait(false)
                : await QueryCommandAsync($"SELECT * FROM {tableName} WHERE {filter}").ConfigureAwait(false);
        }

        public DataTable QueryCommand(string queryString)
        {
            Stopwatch timer = Stopwatch.StartNew();
            DataTable result = new();
            using (Connection = new(ConnectionString))
            {
                using SqlCommand cmd = new(queryString, Connection);
                cmd.Connection.Open();
                using SqlDataAdapter dataAdapter = new() { SelectCommand = cmd };
                dataAdapter.Fill(result);
            }
            TimeSpan timeTaken = timer.Elapsed;
            OnDatabaseQueryCompleted(new DatabaseQueryResultEventArgs()
            {
                SqlCommand = queryString,
                Duration = timeTaken
            });
#if DEBUG
            Console.WriteLine($"{nameof(QueryCommand)} took {timeTaken} to run");
#endif
            return result;
        }

        public async Task<DataTable> QueryCommandAsync(string queryString)
        {
            Stopwatch timer = Stopwatch.StartNew();
            DataTable result;
            using (Connection = new(ConnectionString))
            {
                using SqlCommand cmd = new(queryString, Connection);
                await cmd.Connection.OpenAsync().ConfigureAwait(false);
                using SqlDataReader reader = await cmd.ExecuteReaderAsync().ConfigureAwait(false);
                result = await ReadDataTableAsync(reader).ConfigureAwait(false);
            }
            TimeSpan timeTaken = timer.Elapsed;
            OnDatabaseQueryCompleted(new DatabaseQueryResultEventArgs()
            {
                SqlCommand = queryString,
                Duration = timeTaken
            });
#if DEBUG
            Console.WriteLine($"{nameof(QueryCommandAsync)} took {timeTaken} to run");
#endif
            return result;
        }

        private static async Task<DataTable> ReadDataTableAsync(SqlDataReader reader)
        {
            DataTable result = new();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                string columnName = reader.GetName(i);
                if (string.IsNullOrEmpty(columnName))
                    columnName = $"Column{i + 1}";

                string uniqueColumnName = columnName;
                int suffix = 1;
                while (result.Columns.Contains(uniqueColumnName))
                    uniqueColumnName = $"{columnName}{suffix++}";

                result.Columns.Add(uniqueColumnName, reader.GetFieldType(i));
            }

            while (await reader.ReadAsync().ConfigureAwait(false))
            {
                object[] values = new object[reader.FieldCount];
                reader.GetValues(values);
                result.Rows.Add(values);
            }

            return result;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                Connection?.Dispose();
                Connection = null;
            }
        }
        #endregion
    }
}
