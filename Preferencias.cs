// Use parte do nome mostrado pelo Windows ou o ID completo. Vazio = automático.
static class Preferencias
{
    public const string Saida = "";
    public const string Ponte = "";

    public static Endpoint? Encontrar(IEnumerable<Endpoint> lista, string texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        var opcoes = lista.Where(d => d.Id.Equals(texto.Trim(), StringComparison.OrdinalIgnoreCase)
            || d.Name.Contains(texto.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
        return opcoes.Length == 1 ? opcoes[0] : null;
    }
}
