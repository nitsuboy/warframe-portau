import type { GameTranslationKey } from './en';

export const gamePt: Record<GameTranslationKey, string> = {
  'game.title': 'Portau',
  'game.tagline':
    'O primeiro card game original de Warframe: mãos abertas, Jokers e o intervalo perfeito de 7 pontos.',
  'game.rulesShort':
    'Treze espaços ordenados, quatro cartas à vista para cada lado. Marque 2, 4 ou 7 pela posição, pague para trocar e leve o pote quando o tabuleiro fechar.',
  'game.rulesTitle': 'Como jogar',
  'game.rule.play':
    'Uma carta normal vai para o seu espaço A–K. Um Joker vai para qualquer espaço vazio.',
  'game.rule.score':
    '2 pontos fora do intervalo ocupado, 4 entre distâncias desiguais, 7 exatamente ao centro.',
  'game.rule.trade':
    'Pague 1 ponto para trocar uma carta da mão pela carta do topo. Quatro trocas por partida.',
  'game.rule.mulligan':
    'Sem carta jogável, descarte a mão e compre quatro.',
  'game.rule.joker':
    'Tem a carta real de um espaço com Joker? Gaste o turno para ficar com o Joker.',
  'game.rule.end':
    'O tabuleiro tem 13 espaços. Mais pontos vence; empate é empate.',

  'game.quickMatch': 'Partida rápida',
  'game.createRoom': 'Criar sala',
  'game.playBot': 'Jogar contra bot',
  'game.joinRoom': 'Entrar',
  'game.joinPlaceholder': 'Código da sala',
  'game.queued': 'Procurando um rival…',
  'game.cancelQueue': 'Cancelar',

  'game.waitingRival': 'Aguardando um rival…',
  'game.shareCode': 'Compartilhe este código de sala',
  'game.leave': 'Sair',

  'game.rated': 'Ranqueada',
  'game.casual': 'Casual',
  'game.turn': 'Turno {number}',
  'game.yourTurn': 'Seu turno',
  'game.theirTurn': '{name} está pensando…',
  'game.deck': 'Baralho {count}',
  'game.score': 'Pontos',
  'game.tradesLeft': '{count} trocas restantes',
  'game.you': 'Você',
  'game.opponent': 'Rival',
  'game.bot': 'BOT',
  'game.paused': 'Pausado enquanto um jogador reconecta…',

  'game.board': 'Tabuleiro',
  'game.boardLegend': '2 fora · 4 desiguais · 7 meio',
  'game.yourHand': 'Sua mão',
  'game.opponentHand': 'Mão do rival',
  'game.selectCard': 'Selecione uma carta.',
  'game.playOn': 'Jogar {card} em {slot}',
  'game.chooseSlot': 'Escolha um espaço vazio para o Joker.',
  'game.swapJoker': 'Pegar o Joker',
  'game.swapHint':
    'Você pode pegar o Joker com a carta real correspondente (0 pontos).',
  'game.tradeForPoint': 'Trocar por 1 ponto',
  'game.tradeCard': 'Trocar {card} por 1 ponto',
  'game.mulligan': 'Descartar mão e comprar 4',
  'game.endTurn': 'Encerrar turno',
  'game.mustPlay': 'Você tem uma carta jogável — coloque uma.',
  'game.noPlayable':
    'Nenhuma carta jogável. Troque, faça mulligan ou encerre o turno.',
  'game.cantPlaySelected': 'Essa carta não pode ser jogada agora.',
  'game.fresh': 'Nova',
  'game.joker': 'Joker',

  'game.turnPlay.you': 'Você jogou {card} em {slot} — +{points} pontos.',
  'game.turnPlay.them': '{name} jogou {card} em {slot} — +{points} pontos.',
  'game.turnSwap.you': 'Você trocou {card} pelo Joker em {slot}.',
  'game.turnSwap.them': '{name} trocou {card} pelo Joker em {slot}.',
  'game.turnMulligan.you': 'Você descartou sua mão e comprou quatro.',
  'game.turnMulligan.them': '{name} descartou a mão e comprou quatro.',
  'game.turnEnd.you': 'Você encerrou seu turno.',
  'game.turnEnd.them': '{name} encerrou o turno.',
  'game.turnTimeout.you': 'Seu tempo acabou — turno perdido.',
  'game.turnTimeout.them': 'O tempo de {name} acabou — turno perdido.',
  'game.forfeitWarning':
    '{count}/10 turnos perdidos seguidos. Dez seguidos terminam em empate.',

  'game.matchWin': 'Você vence o duelo.',
  'game.matchLoss': 'Seu rival vence o duelo.',
  'game.matchDraw': 'O duelo termina empatado.',
  'game.endReason.score': 'O tabuleiro encheu. Mais pontos vence.',
  'game.endReason.forfeit': 'Dez turnos foram perdidos seguidos.',
  'game.endReason.abandoned': 'Seu rival deixou o campo.',
  'game.endReason.wo': 'Seu rival desconectou.',
  'game.rematch': 'Revanche',
  'game.rematchWaiting': 'Aguardando seu rival…',
  'game.timeout': 'O tempo acabou.',
  'game.waitingOpponent': 'Aguardando seu rival…',
  'game.opponentThinking': 'Seu rival está pensando…',
  'game.playerThinking': '{name} está pensando…',
};
