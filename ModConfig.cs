using StardewModdingAPI.Utilities;

namespace StardewBlocNotas;

public sealed class ModConfig
{
    /// <summary>Tecla que abre el bloc. Para cerrarlo se usa Esc, porque dentro las letras se escriben.</summary>
    public KeybindList AbrirBloc { get; set; } = KeybindList.Parse("N");

    public bool MostrarIcono { get; set; } = true;
    public int IconoX { get; set; } = 16;
    public int IconoY { get; set; } = 16;
}
