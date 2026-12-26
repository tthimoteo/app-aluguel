using System.Reflection;
using Aluguel.Application.Abstractions;
using Aluguel.Application.Cobrancas;
using Aluguel.Application.Cobrancas.GerarCobranca;
using Aluguel.Application.Common.Behaviors;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Aluguel.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped<ICobrancaGeracaoService, CobrancaGeracaoService>();
        services.AddScoped<SincronizarTotalCobrancaNfse>();
        services.AddScoped<Imoveis.CatalogoOpcoesImovel>();
        return services;
    }
}
