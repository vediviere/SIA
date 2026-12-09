namespace SIA.BuildingBlocks.Application.Exceptions;

/// <summary>
/// Un servicio del que depende la operación respondió de forma inválida o inesperada.
/// El manejador global la convierte en 502.
/// </summary>
public abstract class BadGatewayException : Exception
{
  protected BadGatewayException(string message) : base(message)
  {
  }
}
