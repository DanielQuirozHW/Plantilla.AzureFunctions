namespace Plantilla.AzureFunctions.Mensajes;

/// <summary>
/// El mensaje no se puede procesar nunca (formato incorrecto, falta un dato). Reintentarlo no sirve,
/// así que va directo a la cola de mensajes muertos (dead-letter).
/// </summary>
public sealed class MensajeInvalidoException(string mensaje, Exception? causa = null) : Exception(mensaje, causa);
