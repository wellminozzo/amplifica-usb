using System.Text.Json;

sealed record Ajustes(string? Saida = null, string? Ponte = null, int Ganho = 0, bool? Arquivo = null)
{
    public static readonly string Caminho = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Amplifica", "preferencias.json");

    public static Ajustes Ler(string caminho)
    {
        try
        {
            var dados = JsonSerializer.Deserialize<Ajustes>(File.ReadAllText(caminho)) ?? new();
            return dados with { Ganho = Math.Clamp(dados.Ganho, 0, 18) };
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new();
        }
    }

    public void Salvar(string caminho)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
        string temp = caminho + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this));
        File.Move(temp, caminho, true);
    }
}
