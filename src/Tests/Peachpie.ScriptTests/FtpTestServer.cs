using System;
using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using FubarDev.FtpServer;
using FubarDev.FtpServer.AccountManagement;
using FubarDev.FtpServer.CommandHandlers;
using FubarDev.FtpServer.Commands;
using FubarDev.FtpServer.FileSystem.InMemory;
using Microsoft.Extensions.DependencyInjection;

namespace ScriptsTest
{
    /// <summary>
    /// In-process FTP server with an in-memory file system for <c>tests/ftp</c>.
    /// Listens on 127.0.0.1 on a free port, with a login generated at startup, and supports explicit FTPS with a self-signed certificate.
    /// The connection is handed to the scripts in the <c>PEACHPIE_FTP_TEST_*</c> environment variables of this process,
    /// replacing any set outside, so the tests never use an external server.
    /// </summary>
    static class FtpTestServer
    {
        static readonly Lazy<IFtpServerHost> s_host = new Lazy<IFtpServerHost>(Start, LazyThreadSafetyMode.ExecutionAndPublication);

        /// <summary>Starts the server once and sets the environment variables.</summary>
        public static void EnsureStarted() => _ = s_host.Value;

        static IFtpServerHost Start()
        {
            var user = "peachpie_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            var password = System.Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            var port = GetFreePort();

            var services = new ServiceCollection();
            services.AddFtpServer(builder => builder.UseInMemoryFileSystem());
            services.AddSingleton<IMembershipProvider>(new SingleUserMembershipProvider(user, password));
            services.AddSingleton<IFtpCommandHandlerScanner>(new AssemblyFtpCommandHandlerScanner(typeof(CdUpCommandHandler250).Assembly));
            services.Configure<FtpServerOptions>(o =>
            {
                o.ServerAddress = IPAddress.Loopback.ToString();
                o.Port = port;
            });
            services.Configure<InMemoryFileSystemOptions>(o => o.KeepAuthenticatedUserFileSystem = true); // keep files between connections
            services.Configure<AuthTlsOptions>(o => o.ServerCertificate = CreateCertificate());

            var host = services.BuildServiceProvider().GetRequiredService<IFtpServerHost>();
            host.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
            AppDomain.CurrentDomain.ProcessExit += (s, e) => host.StopAsync(CancellationToken.None).Wait(TimeSpan.FromSeconds(5));

            Environment.SetEnvironmentVariable("PEACHPIE_FTP_TEST_SERVER", IPAddress.Loopback.ToString());
            Environment.SetEnvironmentVariable("PEACHPIE_FTP_TEST_PORT", port.ToString());
            Environment.SetEnvironmentVariable("PEACHPIE_FTP_TEST_USER", user);
            Environment.SetEnvironmentVariable("PEACHPIE_FTP_TEST_PASSWORD", password);

            return host;
        }

        static int GetFreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                return ((IPEndPoint)listener.LocalEndpoint).Port;
            }
            finally
            {
                listener.Stop();
            }
        }

        static X509Certificate2 CreateCertificate()
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            // re-import, so the private key is usable by SslStream on Windows too
            return new X509Certificate2(certificate.Export(X509ContentType.Pfx));
        }

        sealed class SingleUserMembershipProvider : IMembershipProvider
        {
            readonly string _user, _password;

            public SingleUserMembershipProvider(string user, string password)
            {
                _user = user;
                _password = password;
            }

            public Task<MemberValidationResult> ValidateUserAsync(string username, string password)
            {
                if (username == _user && password == _password)
                {
                    var identity = new ClaimsIdentity(new[] { new Claim(ClaimsIdentity.DefaultNameClaimType, username) }, "custom");
                    return Task.FromResult(new MemberValidationResult(MemberValidationStatus.AuthenticatedUser, new ClaimsPrincipal(identity)));
                }

                return Task.FromResult(new MemberValidationResult(MemberValidationStatus.InvalidLogin));
            }
        }
    }

    /// <summary>
    /// CDUP replying 250, as CWD does (RFC 959 says CDUP's replies are identical to CWD's).
    /// FubarDev.FtpServer replies 200, which PHP's <c>ftp_cdup</c> reports as a failure.
    /// </summary>
    [FtpCommandHandler("CDUP")]
    public sealed class CdUpCommandHandler250 : CdUpCommandHandler
    {
        public override async Task<IFtpResponse> Process(FtpCommand command, CancellationToken cancellationToken)
        {
            var response = await base.Process(command, cancellationToken);
            return response != null && response.Code == 200
                ? new FtpResponse(250, "Directory successfully changed.")
                : response;
        }
    }
}
