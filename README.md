# Portaria Quinta de Tamboré

Aplicativo desktop nativo para Windows, em C#/.NET 10. Instalação sem Python. O instalador cria um atalho no menu Iniciar e mantém os dados em `%LOCALAPPDATA%\\QuintaDeTambore\\portaria.json`.

## Recursos implementados
- Configuração inicial de administrador e login com hash PBKDF2 + salt.
- Cadastro de casas, moradores, visitantes e prestadores de serviço.
- Identificação manual e registro de liberação/negação com data, operador e motivo.
- Histórico local e responsável vinculado à casa.
- Consulta de versão nova pelo GitHub Releases.

## Publicar atualização
Faça push de uma tag `vMAJOR.MINOR.PATCH`. O workflow do Windows compila o instalador self-contained e o anexa ao release. O app consulta `NinjaDark76/ctg-releases` e oferece executar o instalador quando encontra uma versão nova.

## Build local
Requer Windows e .NET 10 SDK. Publique `QuintaTambore.Windows` primeiro e passe o caminho do executável para a propriedade `AppPayload` ao publicar `Installer`.

Esta versão cobre o núcleo do acesso. Câmera/biometria, encomendas, reservas, SMTP/WhatsApp, filtros e exportação ainda precisam ser concluídos antes do uso operacional integral.