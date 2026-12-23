using System.Runtime.Serialization.Json;
using Microsoft.Xrm.Sdk;
using Plantilla.AzureFunctions.Mensajes;

namespace Plantilla.AzureFunctions.Tests;

public class LectorMensajeDataverseTests
{
    private static BinaryData Serializar(RemoteExecutionContext contexto)
    {
        using var flujo = new MemoryStream();
        new DataContractJsonSerializer(typeof(RemoteExecutionContext)).WriteObject(flujo, contexto);
        return BinaryData.FromBytes(flujo.ToArray());
    }

    [Fact]
    public void Lee_proceso_y_cliente_de_las_variables_compartidas()
    {
        var contexto = new RemoteExecutionContext { MessageName = "Update", PrimaryEntityName = "account" };
        contexto.SharedVariables[LectorMensajeDataverse.VariableProceso] = "Ejemplo";
        contexto.SharedVariables[LectorMensajeDataverse.VariableCliente] = "clienteA";

        var mensaje = LectorMensajeDataverse.Leer(Serializar(contexto), clientePorDefecto: null);

        Assert.Equal("Ejemplo", mensaje.Proceso);
        Assert.Equal("clienteA", mensaje.Cliente);
        Assert.Equal("account", mensaje.Contexto.PrimaryEntityName);
    }

    [Fact]
    public void Usa_el_cliente_por_defecto_si_el_mensaje_no_lo_trae()
    {
        var contexto = new RemoteExecutionContext();
        contexto.SharedVariables[LectorMensajeDataverse.VariableProceso] = "Ejemplo";

        var mensaje = LectorMensajeDataverse.Leer(Serializar(contexto), clientePorDefecto: "porDefecto");

        Assert.Equal("porDefecto", mensaje.Cliente);
    }

    [Fact]
    public void Sin_proceso_es_mensaje_invalido()
    {
        var contexto = new RemoteExecutionContext();
        Assert.Throws<MensajeInvalidoException>(() => LectorMensajeDataverse.Leer(Serializar(contexto), "x"));
    }

    [Fact]
    public void Un_cuerpo_que_no_es_json_de_dataverse_es_mensaje_invalido()
    {
        Assert.Throws<MensajeInvalidoException>(() => LectorMensajeDataverse.Leer(BinaryData.FromString("hola"), "x"));
    }
}
