using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.Options;
using Serilog.Core;

namespace Platform.Tests.Integration;

internal sealed class GameStubConsumer(IOptions<RabbitMQSettings> broker, BusRouter router) : BasicServiceConsumer(broker, router, Logger.None);
