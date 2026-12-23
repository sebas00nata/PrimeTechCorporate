# O projeto em 5 minutos

Este guia é para quem não programa. Explica o que é o BussTrack, de que peças é feito e onde está cada coisa,
sem termos técnicos. As palavras mais estranhas estão explicadas no separador **Glossário** do Hub.

## O que é o BussTrack

O BussTrack é uma **app de telemóvel** que mostra os autocarros de Samora Correia, Porto Alto e Arados:
as linhas, as paragens, os horários de cada dia e um mapa com o percurso de cada linha.

Os horários mudam conforme o dia (há aulas ou não, fim de semana, feriados, agosto) e a app já escolhe
sozinha os horários certos para hoje. Assim, o passageiro não precisa de ler as tabelas em papel.

## A empresa

A **PrimeTech Corporate** é a empresa (simulada) que criámos para a PAP. O BussTrack é o seu produto.
A empresa tem um site próprio, com quem somos, o produto e os contactos.

## As peças do projeto

O projeto tem quatro peças que trabalham juntas:

| Peça | O que é | Quem a usa |
|---|---|---|
| App BussTrack | A aplicação Android com linhas, horários e mapa | Os passageiros |
| Site do BussTrack | Apresenta o produto, cria contas e tem o painel do CEO | Passageiros e administradores |
| Site da PrimeTech | O site institucional da empresa | Quem quer conhecer a empresa |
| Base de dados | Guarda linhas, paragens, horários e contas, na internet | A app e o site (por trás) |

### Como as peças se ligam

1. A **base de dados** (no Supabase) guarda os horários e as contas.
2. A **app** vai buscar os horários à base de dados e guarda uma cópia no telemóvel, para funcionar sem rede.
3. A conta cria-se no **site do BussTrack**, que depois abre a app já com a sessão iniciada.
4. No **painel do CEO**, os administradores gerem as contas e os cargos.

## Em que ponto estamos

Está **feito**: a app do passageiro (Início, Autocarros, Mapa, Horários e Perfil), as linhas e os horários,
o mapa com os percursos e o calendário escolar.

Está **em curso**: a base de dados e o servidor, as contas no site e na app, e o painel do CEO.

Está **por fazer**: o modo condutor e os autocarros em tempo real, os testes finais e a publicação na Google Play.

O separador **Início** do Hub mostra sempre o estado mais recente.

## Onde está cada coisa

Tudo está guardado num só sítio, o **repositório** no GitHub, que guarda também o histórico de todas as mudanças.
Neste Hub cada coisa tem o seu separador:

- **Sites**: os dois sites, que se veem no browser.
- **App** e **Base de dados**: explicações de cada uma (o código fica para o modo programador).
- **Apresentação e guiões**: a apresentação da PAP e o guião do que cada um diz.
- **Documentação**: este guia, os fluxogramas dos sites e as notas técnicas.
- **Empresa**: o flyer, o cartão de visita, os guias das marcas e os documentos de negócio deste PC.

## Como apresentar

1. No **Início**, carrega em **Apresentar a PAP**.
2. Muda de slide com as setas **←** e **→** do teclado.
3. Para voltar ao Hub, carrega em **Voltar** (ou na tecla **Esc**).

O **Guião do grupo** diz o que cada pessoa diz em cada slide. Pode imprimir-se.

## Dicas para usar o Hub

- Carrega num cartão para ver a **ficha** do projeto: o que é, para que serve e como se vê.
- Usa a caixa **Procurar** (ou a tecla **Ctrl+F**) para encontrar um projeto ou uma palavra do glossário.
- Nos documentos, os botões **A−** e **A+** mudam o tamanho da letra, e o índice à esquerda leva a cada parte.
- O **Modo programador** (no canto de cima) mostra também os botões para abrir o código. Quem não programa pode deixá-lo desligado.
