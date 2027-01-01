# Amplifica 2.1

[**Baixar Amplifica para Windows x64**](https://github.com/wellminozzo/amplifica-usb/releases/latest/download/Amplifica-win-x64.exe) · [Notas da versão](https://github.com/wellminozzo/amplifica-usb/releases/latest)

Controle de ganho de 0 a +18 dB com limitador de picos. O executável inclui o .NET e dispensa instalação. Feche a versão anterior antes de abrir. O arquivo não tem assinatura digital.

## Preferências automáticas da versão 2.1

Escolha a saída, a ponte, o modo de reprodução e o ganho na janela. O Amplifica salva cada alteração automaticamente para o usuário atual do Windows. Ao reabrir, confira o ganho e clique em **Ativar amplificação** ou **Reproduzir**. A reprodução não começa sozinha.

- **Trocar de saída** zera o ganho para evitar um salto de volume. Ajuste o ganho depois de selecionar o destino.
- **Saída desconectada** faz o programa sugerir outra saída com 0 dB. Se a ponte salva estiver indisponível, reconecte o dispositivo e clique em **Atualizar** ou escolha outra ponte.
- **Atualização da versão 2.0** exige escolher as preferências uma vez, pois a versão anterior não gravava essas escolhas.
- **Para restaurar os padrões**, feche o Amplifica, abra `%LOCALAPPDATA%\Amplifica` no Explorador de Arquivos e renomeie `preferencias.json` para `preferencias.bak`. O programa criará um novo arquivo quando você alterar uma opção.

## Escolher a saída na janela

Em **Ouvir em**, selecione suas caixas, fones, monitor ou outra saída ativa do Windows. Clique em **Atualizar** depois de conectar um dispositivo. Não é necessário editar código. A compatibilidade depende do driver e do suporte ao WASAPI compartilhado.

| Modo | O que amplifica | Saídas necessárias |
| --- | --- | --- |
| Som do Windows | Aplicativos que seguem a saída padrão de mídia | Duas saídas diferentes, físicas ou virtuais |
| Arquivo local | Apenas o arquivo que você abrir no Amplifica | Uma saída |

### Som do Windows

1. Escolha **Som do Windows** e selecione onde quer ouvir o áudio.
2. Em **Ponte temporária**, escolha outra saída livre. Por exemplo, para ouvir nas caixas integradas, use uma saída HDMI ativa sem reprodução audível. Não selecione uma saída que esteja transmitindo para terceiros. **A ponte também recebe o áudio original.**
3. Clique em **Ativar amplificação**. O programa muda a saída padrão de mídia para a ponte, captura o áudio via WASAPI e reproduz o sinal processado no destino escolhido.
4. Comece em +3 dB. Reduza se houver distorção. O ganho digital não aumenta a potência física das caixas.
5. Clique em **Parar** antes de trocar de dispositivo. Parar ou fechar a janela tenta restaurar as saídas anteriores. **Zerar** mantém o processamento em 0 dB.

Se houver eco, confira se a ponte também está tocando. Pode haver atraso. Aplicativos com saída fixa ou modo exclusivo podem ignorar a ponte. Se o programa for encerrado à força, selecione novamente a saída em **Configurações > Sistema > Som**.

### Arquivo local

Escolha **Arquivo local**, selecione a saída, clique em **Escolher arquivo** e depois em **Reproduzir**. Experimente um WAV ou MP3. Os formatos dependem dos codecs do Windows. A saída padrão permanece inalterada. Com uma única saída, este modo não amplifica o navegador, jogos ou outros aplicativos.

## Como alterar a saída no código

Este tutorial opcional define os padrões da primeira abertura. As escolhas salvas pela interface têm prioridade sobre os valores do código. Para testar novos padrões, renomeie o arquivo de preferências conforme descrito acima.

1. Instale o SDK do .NET 9 no Windows. Baixe o código pelo botão **Code > Download ZIP** no GitHub, extraia e abra o PowerShell na pasta que contém `Amplifica.csproj`.
2. Liste os nomes e identificadores de reprodução disponíveis no seu PC.

   ```powershell
   dotnet run -- --listar
   ```

3. Abra [Preferencias.cs](Preferencias.cs) em um editor de texto. Altere somente os valores entre aspas nas duas linhas abaixo. Neste exemplo, a pessoa quer ouvir pela Realtek e tem uma saída HDMI livre identificada pelo driver NVIDIA.

   ```csharp
   public const string Saida = "Realtek";
   public const string Ponte = "NVIDIA High Definition Audio";
   ```

   Substitua pelos nomes do seu computador. Um trecho do nome basta se identificar uma única saída. A busca ignora maiúsculas e minúsculas. Para nomes repetidos, cole o ID completo retornado no passo 2, incluindo as chaves. A ponte precisa ser diferente do destino.

   Com `Saida = ""`, o programa prefere a saída padrão de mídia. Com `Ponte = ""`, a escolha fica para o usuário. Se não houver correspondência única, o programa usa esses mesmos comportamentos. Para usar só arquivos locais, deixe a ponte vazia.

4. Salve o arquivo e teste com `dotnet run`. Confira a seleção na janela e feche o programa.
5. Para gerar seu próprio executável portátil, rode o comando abaixo.

   ```powershell
   dotnet publish Amplifica.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o app
   ```

   Abra `app\Amplifica.exe`. O executável baixado anteriormente continua com as preferências originais. Para desfazer, volte as duas strings para `""` e compile de novo.

## Diagnóstico

`dotnet run -- --test` verifica o ganho e o limitador com 1, 2, 6 e 8 canais e tenta tocar um WAV silencioso em cada saída ativa. Não altera o dispositivo padrão nem mede a potência das caixas.

O projeto usa Windows Forms e [NAudio.Wasapi 2.2.1](NAudio-LICENSE.txt).
