import {interpolate, useCurrentFrame} from 'remotion';
import {COR, PRENDER, SAIR} from '../marca';

/** Frase grande, à esquerda. Entra e (se tiver fim) sai; nunca há duas ao mesmo tempo no mesmo sítio. */
export const Frase: React.FC<{
  de: number; ate?: number; x?: number; y: number; largura?: number; tamanho?: number; cor?: string; peso?: number; children: React.ReactNode;
}> = ({de, ate, x = 72, y, largura = 560, tamanho = 50, cor = COR.texto, peso = 600, children}) => {
  const f = useCurrentFrame();
  const entra = interpolate(f, [de, de + 16], [0, 1], {...PRENDER, easing: SAIR});
  const sai = ate === undefined ? 1 : interpolate(f, [ate - 8, ate], [1, 0], PRENDER);
  return (
    <div style={{position: 'absolute', left: x, top: y, width: largura, fontFamily: 'Sora', fontWeight: peso, fontSize: tamanho,
      lineHeight: 1.2, letterSpacing: '-0.02em', color: cor, opacity: entra * sai, translate: `0 ${(1 - entra) * 14}px`, textWrap: 'balance'}}>
      {children}
    </div>
  );
};
