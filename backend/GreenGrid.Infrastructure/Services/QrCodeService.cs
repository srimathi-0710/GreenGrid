using GreenGrid.Application.Interfaces;
using QRCoder;

namespace GreenGrid.Infrastructure.Services;

public class QrCodeService : IQrCodeService
{
    public string GenerateSvg(string payload)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
        var svg = new SvgQRCode(data);
        return svg.GetGraphic(4);
    }
}
