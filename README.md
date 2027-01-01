# Amplifica USB

Aplicativo para Windows que aumenta o volume de gravações baixas nas caixas conectadas à **USB PnP Audio Device**. O controle vai de 0 a +18 dB e inclui um limitador de picos.

## Baixar para Windows x64

**[Baixar Amplifica USB (.exe, 50,6 MB)](https://github.com/wellminozzo/amplifica-usb/releases/latest/download/Amplifica-USB-win-x64.exe)**

Salve e abra o arquivo. O .NET já está incluído. Não é preciso instalar o SDK nem compilar. O executável não tem assinatura digital.

Requer uma saída USB PnP Audio Device e uma saída digital S/PDIF disponível. Consulte as [notas da versão](https://github.com/wellminozzo/amplifica-usb/releases/latest) para verificar o SHA-256.

## Como usar

1. Deixe a porta digital **S/PDIF** livre. Enquanto o ganho estiver ativo, qualquer equipamento ligado a ela também poderá reproduzir o áudio.
2. Em **Configurações > Sistema > Som**, selecione **Alto-falantes (USB PnP Audio Device)** como saída padrão. Mantenha a saída digital S/PDIF habilitada.
3. Abra `Amplifica-USB-win-x64.exe` ou, se compilou o projeto, `app\Amplifica.exe`.
4. Clique em **Ativar amplificação**. Reproduza algo e suba o controle aos poucos, começando em **+3 dB**.
5. Use **Zerar** para voltar a 0 dB mantendo o processamento ativo. Clique em **Desligar** ou feche a janela para restaurar a saída USB.

| Ganho | Multiplicação aproximada da amplitude antes do limitador |
| --- | ---: |
| 0 dB | 1× |
| +3 dB | 1,4× |
| +6 dB | 2× |
| +12 dB | 4× |
| +18 dB | 7,9× |

Esses fatores se referem ao sinal digital. O volume percebido depende da gravação e da potência das caixas. O limitador reduz o ganho nos picos. Se ouvir estalos ou distorção, diminua o ganho.

## Como funciona

O programa muda temporariamente a saída padrão de mídia para S/PDIF, captura o áudio pelo retorno WASAPI (loopback), aplica o ganho e envia o resultado à placa USB. A saída padrão de comunicações permanece como estava. Esse caminho pode adicionar um pequeno atraso.

## Solução de problemas

- **Sem som depois de uma interrupção** — selecione novamente a saída USB em **Configurações > Sistema > Som**.
- **Um aplicativo continua com o mesmo volume** — no mixer de volume do Windows, ajuste a saída desse aplicativo para **Padrão** e reabra-o. Aplicativos que usam diretamente a USB ou o modo exclusivo podem ignorar o processamento.
- **Dispositivo ausente** — conecte a placa USB e habilite a saída digital. O programa procura os nomes que contêm `USB PnP Audio Device` e `S/PDIF` ao abrir.
- **Formato incompatível** — em **Mais configurações de som > Reprodução**, abra **Propriedades > Avançado** de cada saída e configure ambas para estéreo a 48.000 Hz.

## Compilar no Windows

Instale o SDK do .NET 9. No PowerShell, dentro da pasta do projeto, execute:

```powershell
dotnet publish .\Amplifica.csproj -c Release -o app --no-self-contained
.\app\Amplifica.exe
```

O comando restaura a dependência NAudio.Wasapi 2.2.1 pelo NuGet. Para usar em outro computador, copie a pasta `app` inteira e instale o .NET Desktop Runtime 9. Os arquivos compilados ficam fora do Git.

## Diagnóstico opcional

Feche o programa e interrompa a reprodução antes de testar. O diagnóstico altera temporariamente a saída padrão de mídia e tenta restaurar a USB ao terminar.

```powershell
dotnet .\app\Amplifica.dll --test
```

Em uma execução normal, os primeiros valores ficam próximos de 0,80 e 0,97. Em seguida, aparecem `True`, `Playing OK`, `True` e o identificador da saída de comunicações. O teste verifica o processamento e a troca de dispositivos. Ele não mede o volume físico das caixas.
