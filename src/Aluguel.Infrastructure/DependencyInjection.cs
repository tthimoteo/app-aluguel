using Aluguel.Application.Abstractions;
using Aluguel.Domain.Fiscal;
using Aluguel.Infrastructure.Identity;
using Aluguel.Infrastructure.Integrations.BoletoBancario;
using Aluguel.Infrastructure.Integrations.NfseNacional;
using Aluguel.Infrastructure.Assinaturas;
using Aluguel.Infrastructure.Email;
using Aluguel.Infrastructure.Integrations.PixInter;
using Aluguel.Infrastructure.Integrations.Recibo;
using Aluguel.Infrastructure.Persistence;
using Aluguel.Infrastructure.Persistence.Repositories;
using Aluguel.Infrastructure.Security;
using Aluguel.Infrastructure.Storage;
using Aluguel.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Aluguel.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Render injeta URI postgres://; Npgsql/EF exige Host=... (ver PostgresConnectionString).
        var connectionString = PostgresConnectionString.Normalize(
            configuration.GetConnectionString("Postgres")
            ?? configuration["DATABASE_URL"]);

        // Resolução de tenant: default nulo (a API registra a versão baseada no JWT ao habilitar auth).
        services.AddScoped<ICurrentTenant, NullCurrentTenant>();

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());

        services.AddIdentityCore<AppUser>(o =>
            {
                o.Password.RequiredLength = 10;
                o.User.RequireUniqueEmail = true;
                o.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddRoles<AppRole>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUsuarioService, UsuarioService>();

        services.AddScoped<IPlanoRepository, PlanoRepository>();
        services.AddScoped<ITenantStore, TenantStore>();
        services.AddScoped<IClienteRepository, ClienteRepository>();
        services.AddScoped<IAssinaturaRepository, AssinaturaRepository>();
        services.AddScoped<IImovelRepository, ImovelRepository>();
        services.AddScoped<IInquilinoRepository, InquilinoRepository>();
        services.AddScoped<IContratoRepository, ContratoRepository>();
        services.AddScoped<ICertificadoDigitalRepository, CertificadoDigitalRepository>();
        services.AddScoped<ICobrancaRepository, CobrancaRepository>();
        services.AddScoped<IIntegracaoBoletoRepository, IntegracaoBoletoRepository>();
        services.AddScoped<IRelatorioRepository, RelatorioRepository>();
        services.AddScoped<IAuditoriaService, AuditoriaService>();
        services.AddScoped<IManutencaoDadosService, ManutencaoDadosService>();

        var storageOpts = configuration.GetSection(StorageOptions.SectionName).Get<StorageOptions>()
            ?? new StorageOptions();
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));

        if (storageOpts.IsSupabase)
        {
            if (string.IsNullOrWhiteSpace(storageOpts.SupabaseUrl)
                || string.IsNullOrWhiteSpace(storageOpts.SupabaseServiceRoleKey))
                throw new InvalidOperationException(
                    "Storage:Provider=Supabase exige Storage:SupabaseUrl e Storage:SupabaseServiceRoleKey.");

            services.AddHttpClient(SupabaseFileStorage.HttpClientName, client =>
            {
                var baseUrl = storageOpts.SupabaseUrl!.TrimEnd('/') + "/storage/v1/";
                client.BaseAddress = new Uri(baseUrl);
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", storageOpts.SupabaseServiceRoleKey);
                client.DefaultRequestHeaders.TryAddWithoutValidation("apikey", storageOpts.SupabaseServiceRoleKey);
                client.Timeout = TimeSpan.FromMinutes(5);
            });
            services.AddSingleton<IFileStorage, SupabaseFileStorage>();
        }
        else
        {
            services.AddSingleton<IFileStorage, LocalFileStorage>();
        }
        services.AddSingleton<IReciboPagamentoPdfGenerator, ReciboPagamentoPdfGenerator>();

        services.AddSingleton<ISecretProtector, AesSecretProtector>();
        services.AddSingleton<INfsePdfGenerator, NfseDanfsePdfGenerator>();
        services.AddSingleton(TimeProvider.System);
        services.AddHostedService<AssinaturaCicloHostedService>();
        services.AddHttpClient();
        services.AddHttpClient(nameof(BrasilApiMunicipioEmitenteCnpj), client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
        });
        services.AddSingleton<IMunicipioEmitenteCnpj, BrasilApiMunicipioEmitenteCnpj>();

        services.Configure<NfseOptions>(opts =>
        {
            var s = configuration.GetSection(NfseOptions.SectionName);
            if (s["Ambiente"] is { Length: > 0 } amb) opts.Ambiente = amb;
            if (s["VerAplic"] is { Length: > 0 } ver) opts.VerAplic = ver;
            if (s["SeriePadrao"] is { Length: > 0 } ser) opts.SeriePadrao = ser;
            if (s["CodigoMunicipioIbgePadrao"] is { Length: > 0 } mun) opts.CodigoMunicipioIbgePadrao = mun;
            if (s["CodigoTributacaoNacionalPadrao"] is { Length: > 0 } trib) opts.CodigoTributacaoNacionalPadrao = trib;
            if (decimal.TryParse(s["PercentualTotTribSn"], System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture, out var p))
                opts.PercentualTotTribSn = p;
            if (s["FinNfse"] is { Length: > 0 } fin) opts.FinNfse = fin;
            if (s["CodigoIndicadorOperacaoIbsCbs"] is { } ind)
                opts.CodigoIndicadorOperacaoIbsCbs = string.IsNullOrWhiteSpace(ind) ? null : ind;
            if (s["CstIbsCbs"] is { Length: > 0 } cst) opts.CstIbsCbs = cst;
            if (s["ClassificacaoTributariaIbsCbs"] is { Length: > 0 } cls) opts.ClassificacaoTributariaIbsCbs = cls;
            if (bool.TryParse(s["IncluirIbsCbs"], out var ibs)) opts.IncluirIbsCbs = ibs;
            if (s["CodigoNbsPadrao"] is { } nbsCfg)
                opts.CodigoNbsPadrao = string.IsNullOrWhiteSpace(nbsCfg)
                    ? NfseCodigosPadrao.CodigoNbsResidencial
                    : nbsCfg;
            if (bool.TryParse(s["EnviarImPrestador"], out var im)) opts.EnviarImPrestador = im;
        });
        services.Configure<Aluguel.Application.Fiscal.CbsResidencialOptions>(opts =>
        {
            var s = configuration.GetSection(Aluguel.Application.Fiscal.CbsResidencialOptions.SectionName);
            if (decimal.TryParse(s["DescontoTarifaSocial"], System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture, out var desc))
                opts.DescontoTarifaSocial = desc;
            if (decimal.TryParse(s["AliquotaTarifaSocialPercentual"], System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture, out var aliTs))
                opts.AliquotaTarifaSocialPercentual = aliTs;
            if (decimal.TryParse(s["AliquotaIbsTarifaSocialPercentual"], System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture, out var aliIbsTs))
                opts.AliquotaIbsTarifaSocialPercentual = aliIbsTs;
            if (decimal.TryParse(s["AliquotaSemTarifaSocialPercentual"], System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture, out var aliSem))
                opts.AliquotaSemTarifaSocialPercentual = aliSem;
            if (decimal.TryParse(s["AliquotaIbsSemTarifaSocialPercentual"], System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture, out var aliIbsSem))
                opts.AliquotaIbsSemTarifaSocialPercentual = aliIbsSem;
        });
        services.AddSingleton<ICbsResidencialConfig, CbsResidencialConfig>();
        var nfseAmbiente = configuration[$"{NfseOptions.SectionName}:Ambiente"] ?? "Mock";
        if (string.Equals(nfseAmbiente, "Mock", StringComparison.OrdinalIgnoreCase))
            services.AddScoped<INfseNacionalProvider, MockNfseNacionalProvider>();
        else
            services.AddScoped<INfseNacionalProvider, SefinNfseNacionalProvider>();

        services.Configure<BoletoOptions>(opts =>
        {
            var s = configuration.GetSection(BoletoOptions.SectionName);
            if (s["Ambiente"] is { Length: > 0 } amb) opts.Ambiente = amb;
            var urls = s.GetSection("BaseUrls");
            foreach (var child in urls.GetChildren())
            {
                if (!string.IsNullOrWhiteSpace(child.Key) && !string.IsNullOrWhiteSpace(child.Value))
                    opts.BaseUrls[child.Key] = child.Value!;
            }
        });

        services.AddScoped<IBoletoProvider, ItauBoletoProvider>();
        services.AddScoped<IBoletoProvider, BradescoBoletoProvider>();
        services.AddScoped<IBoletoProvider, BancoDoBrasilBoletoProvider>();
        services.AddScoped<IBoletoProvider, SantanderBoletoProvider>();
        services.AddScoped<IBoletoProvider, CaixaBoletoProvider>();
        services.AddScoped<IBoletoProvider, SicrediBoletoProvider>();
        services.AddScoped<IBoletoProvider, MercadoPagoBoletoProvider>();
        services.AddScoped<IBoletoProvider, InterBoletoProvider>();
        services.AddScoped<IBoletoProvider, C6BoletoProvider>();
        services.AddScoped<IBoletoProvider, NubankBoletoProvider>();
        services.AddScoped<IBoletoProviderFactory, BoletoProviderFactory>();

        services.Configure<InterPixOptions>(opts =>
        {
            var s = configuration.GetSection(InterPixOptions.SectionName);
            if (s["Ambiente"] is { Length: > 0 } amb) opts.Ambiente = amb;
            if (s["UrlBase"] is { Length: > 0 } url) opts.UrlBase = url;
            if (s["ClientId"] is { Length: > 0 } cid) opts.ClientId = cid;
            if (s["ClientSecret"] is { Length: > 0 } sec) opts.ClientSecret = sec;
            if (s["ContaCorrente"] is { Length: > 0 } cc) opts.ContaCorrente = cc;
            if (s["ChavePix"] is { Length: > 0 } chave) opts.ChavePix = chave;
            if (s["CertificadoPath"] is { Length: > 0 } path) opts.CertificadoPath = path;
            if (s["CertificadoSenha"] is { Length: > 0 } senha) opts.CertificadoSenha = senha;
            if (s["BeneficiarioNome"] is { Length: > 0 } nome) opts.BeneficiarioNome = nome;
            if (s["BeneficiarioCnpj"] is { Length: > 0 } cnpj) opts.BeneficiarioCnpj = cnpj;
            if (s["BeneficiarioBanco"] is { Length: > 0 } banco) opts.BeneficiarioBanco = banco;
            if (s["BeneficiarioContaCorrente"] is { Length: > 0 } bcc) opts.BeneficiarioContaCorrente = bcc;
            if (int.TryParse(s["ExpiracaoSegundosPadrao"], out var exp)) opts.ExpiracaoSegundosPadrao = exp;
        });
        var interPixOpts = new InterPixOptions();
        configuration.GetSection(InterPixOptions.SectionName).Bind(interPixOpts);
        services.AddInterPixHttpClient(interPixOpts);
        var interPixAmbiente = configuration[$"{InterPixOptions.SectionName}:Ambiente"] ?? "Mock";
        if (string.Equals(interPixAmbiente, "Mock", StringComparison.OrdinalIgnoreCase))
            services.AddScoped<IInterPixProvider, MockInterPixProvider>();
        else
            services.AddScoped<IInterPixProvider, InterPixProvider>();

        services.Configure<EmailOptions>(opts =>
        {
            var s = configuration.GetSection(EmailOptions.SectionName);
            s.Bind(opts);
            // Graph OAuth2
            if (configuration["EMAIL_GRAPH_TENANT_ID"] is { Length: > 0 } gt) opts.GraphTenantId = gt;
            if (configuration["EMAIL_GRAPH_CLIENT_ID"] is { Length: > 0 } gc) opts.GraphClientId = gc;
            if (configuration["EMAIL_GRAPH_CLIENT_SECRET"] is { Length: > 0 } gs) opts.GraphClientSecret = gs;
            if (configuration["EMAIL_GRAPH_SENDER"] is { Length: > 0 } gsend) opts.GraphSenderUser = gsend;
            // SMTP legado
            if (configuration["EMAIL_SMTP_USER"] is { Length: > 0 } eu) opts.SmtpUser = eu;
            if (configuration["EMAIL_SMTP_PASSWORD"] is { Length: > 0 } ep) opts.SmtpPassword = ep;
            if (configuration["EMAIL_SMTP_HOST"] is { Length: > 0 } eh) opts.SmtpHost = eh;
        });
        var emailOptsBound = new EmailOptions();
        configuration.GetSection(EmailOptions.SectionName).Bind(emailOptsBound);
        if (configuration["EMAIL_GRAPH_TENANT_ID"] is { Length: > 0 } envTenant)
            emailOptsBound.GraphTenantId = envTenant;
        if (configuration["EMAIL_GRAPH_CLIENT_ID"] is { Length: > 0 } envClient)
            emailOptsBound.GraphClientId = envClient;
        if (configuration["EMAIL_GRAPH_CLIENT_SECRET"] is { Length: > 0 } envSecret)
            emailOptsBound.GraphClientSecret = envSecret;
        if (configuration["EMAIL_GRAPH_SENDER"] is { Length: > 0 } envSender)
            emailOptsBound.GraphSenderUser = envSender;
        if (configuration["EMAIL_SMTP_USER"] is { Length: > 0 } envUser)
            emailOptsBound.SmtpUser = envUser;
        if (configuration["EMAIL_SMTP_PASSWORD"] is { Length: > 0 } envPass)
            emailOptsBound.SmtpPassword = envPass;

        var forcarMock = string.Equals(emailOptsBound.Ambiente, "Mock", StringComparison.OrdinalIgnoreCase);
        var temGraph = !string.IsNullOrWhiteSpace(emailOptsBound.GraphTenantId)
            && !string.IsNullOrWhiteSpace(emailOptsBound.GraphClientId)
            && !string.IsNullOrWhiteSpace(emailOptsBound.GraphClientSecret);
        var forcarGraph = string.Equals(emailOptsBound.Ambiente, "Graph", StringComparison.OrdinalIgnoreCase);
        var temSmtp = !string.IsNullOrWhiteSpace(emailOptsBound.SmtpUser)
            && !string.IsNullOrWhiteSpace(emailOptsBound.SmtpPassword);
        var forcarSmtp = string.Equals(emailOptsBound.Ambiente, "Smtp", StringComparison.OrdinalIgnoreCase);

        if (!forcarMock && (forcarGraph || temGraph) && temGraph)
            services.AddSingleton<IEmailSender, GraphEmailSender>();
        else if (!forcarMock && (forcarSmtp || temSmtp) && temSmtp)
            services.AddSingleton<IEmailSender, SmtpEmailSender>();
        else
            services.AddSingleton<IEmailSender, LoggingEmailSender>();

        return services;
    }
}
