using System.Text.Json;
using CartIQ.Application.Files.Commands.UpdateState;
using CartIQ.Application.Messaging;
using CartIQ.Application.OCR.Interfaces;
using CartIQ.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CartIQ.Application.OCR.Commands;

public class DoOcrCommandHandler : IRequestHandler<DoOcrCommand>
{
    private readonly IOcrService _ocrService;
    private IRawOcrResultsRepository _rawOcrResultsRepository;
    private ISender _mediator;
    private readonly ILogger<DoOcrCommandHandler> _logger;
    
    public DoOcrCommandHandler(IOcrService ocrService, 
        IRawOcrResultsRepository rawOcrResultsRepository, 
        ISender mediator,
        ILogger<DoOcrCommandHandler> logger)
    {
        _ocrService = ocrService;    
        _rawOcrResultsRepository = rawOcrResultsRepository;
        _mediator = mediator;
        _logger = logger;
    }
    
    public async Task Handle(DoOcrCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await _mediator.Send(new UpdateFileStateCommand(request.FileId, FileState.OcrStarted));
            _logger.LogDebug("Started OCR for receipt {receipt}", request.ReceiptId);
            var ocrResult = await _ocrService.DoOcr(request.ReceiptId, cancellationToken);
            
            _logger.LogDebug("Persisting OCR result for receipt {receipt}, Result: {result}", request.ReceiptId,  ocrResult);
            await _rawOcrResultsRepository.AddRawOcrResult(request.ReceiptId, ocrResult, cancellationToken);
            _logger.LogDebug("Finished OCR for receipt {receipt}", request.ReceiptId);
        }
        catch (Exception e)
        {
            _logger.LogError("OCR failed for receipt {receipt}", request.ReceiptId);
            await _mediator.Send(new UpdateFileStateCommand(request.FileId, FileState.OcrError), cancellationToken);
            throw;
        }
    }
}