using AuctionGrpc;
using Grpc.Core;

namespace AuctionGrpcService.Services;

public sealed class AuctionCalculatorService : AuctionCalculator.AuctionCalculatorBase
{
    public override Task<CalcReply> AddBidStep(CalcRequest request, ServerCallContext context)
        => Task.FromResult(new CalcReply { Result = request.A + request.B });

    public override Task<CalcReply> SubtractDeposit(CalcRequest request, ServerCallContext context)
        => Task.FromResult(new CalcReply { Result = request.A - request.B });

    public override Task<CalcReply> MultiplyLotTotal(CalcRequest request, ServerCallContext context)
        => Task.FromResult(new CalcReply { Result = request.A * request.B });

    public override Task<CalcReply> DivideSplitShare(CalcRequest request, ServerCallContext context)
    {
        if (request.B == 0)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "Không thể chia cho 0: số phần chia (b) phải khác 0."));
        }

        return Task.FromResult(new CalcReply { Result = request.A / request.B });
    }
}
