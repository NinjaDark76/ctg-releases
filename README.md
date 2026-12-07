# Portaria — Quinta de Tamboré (Windows)

Aplicativo desktop nativo para Windows 10/11 x64, implementado em C#/.NET 10. Não requer Python nem navegador. O instalador é autocontido.

## Instalação

Baixe `Instalar-Portaria-Quinta-de-Tambore.exe` na página Releases e execute. O instalador cria um atalho no menu Iniciar, instala a versão em `%LOCALAPPDATA%\\Programs\\QuintaDeTambore\\<versão>` e abre o aplicativo. Na primeira execução, crie a conta administradora.

## Recursos implementados

- Login com hash de senha, perfis Administrador/Porteiro/Morador e vínculo de morador à casa.
- Cadastros de casas, moradores, visitantes e prestadores; captura de webcam ou seleção de foto; confirmação de consentimento; bloqueio de visitantes e exclusão/anônimização de dados pessoais.
- Tela de portaria para localizar visitante/morador, consultar foto de referência, registrar autorização/negação, motivo e histórico.
- Autorizações de visitantes vinculadas à casa, com validade ou recorrência.
- Registro e retirada de encomendas, foto, dimensões, rastreio, responsável e notificação por e-mail SMTP configurável.
- Reservas de quadra com prevenção de conflito e regras configuráveis de limite semanal, duração, antecedência, horário e cancelamento.
- Histórico de acessos com busca e exportação CSV; auditoria administrativa; histórico de notificações.
- Dados e fotos protegidos localmente com DPAPI do Windows. Atualização consultada pelo GitHub Releases.

## Limitações desta versão

- A captura tenta webcam local compatível com a interface VFW do Windows e oferece alternativa para abrir o app Câmera do Windows e carregar a foto salva. Alguns dispositivos não aparecem pela interface VFW. Não há suporte RTSP/IP CCTV implementado.
- A tela permite identificação manual com foto de referência. Não existe reconhecimento biométrico facial nem comparação automática.
- WhatsApp abre uma conversa via `wa.me`; não envia mensagens automaticamente pela API oficial.
- E-mail SMTP depende de configuração válida. O lembrete de encomendas pode ser configurado, mas o envio periódico automático ainda não está implementado.
- Dados são locais a uma conta Windows e a um computador. Não existe API/servidor de sincronização entre portarias ou portal web/mobile.
- Senhas/arquivos protegidos por DPAPI são vinculados ao perfil Windows que os criou; para migração, use exportação/backup compatível, não copie o JSON cifrado para outro usuário.
- Instalador ainda não possui assinatura de código Microsoft.

## Dados e backup

Os dados ficam em `%LOCALAPPDATA%\\QuintaDeTambore\\portaria.json`; fotos cifradas ficam na subpasta `photos`. Mantenha cópia de segurança. Desinstalar ou atualizar não remove a pasta de dados.

## Compilar

Requer .NET 10 SDK no Windows. O workflow `.github/workflows/release.yml` gera o executável autocontido e publica o instalador em Releases a cada atualização na branch `main`.

