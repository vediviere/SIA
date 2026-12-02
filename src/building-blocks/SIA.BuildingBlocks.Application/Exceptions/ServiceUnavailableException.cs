namespace SIA.BuildingBlocks.Application.Exceptions;

/// <summary>
/// Un servicio del que depende la operación no respondió a tiempo o no fue alcanzable.
/// El manejador global la convierte en 503.
/// </summary>
public abstract class ServiceUnavailableException : Exception
{
  protected ServiceUnavailableException(string message) : base(message)
  {
  }
}
