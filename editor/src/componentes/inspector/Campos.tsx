import { IconAlignCenter, IconAlignLeft, IconAlignRight } from "@tabler/icons-react";
import { editarTema, useEstado } from "../../estado/tienda";
import { useT } from "../../i18n";
import { textoSensor } from "../../tema/formato";
import { FUENTES } from "../../tema/fuentes";
import { actualizarCapa } from "../../tema/operaciones";
import type { AjusteFondo, Alineacion, Capa, CapaEsfera, CapaEspejo, CapaMedidor, CapaReloj, CapaSensor, CapaTexto, EstiloFondoReloj, FormatoReloj, FormatoValor, PosicionEtiqueta } from "../../tema/tipos";
import { SelectorColor } from "../ui/Color";
import { Campo, CampoNumero, CampoTexto, Casilla, Deslizador, Segmentos, Selector } from "../ui/Controles";
import { BuscadorSensor } from "./BuscadorSensor";

function useCambiar(capa: Capa) {
  return (cambios: Partial<Capa>) => editarTema((t) => actualizarCapa(t, capa.id, cambios));
}

function Alinear({ valor, onCambio }: { valor: Alineacion; onCambio: (v: Alineacion) => void }) {
  const t = useT();
  return (
    <Segmentos
      etiqueta={t("inspector.alineacion")}
      valor={valor}
      onCambio={onCambio}
      opciones={[
        { valor: "Izquierda", texto: <IconAlignLeft size={16} aria-hidden />, nombre: t("inspector.izquierda") },
        { valor: "Centro", texto: <IconAlignCenter size={16} aria-hidden />, nombre: t("inspector.centro") },
        { valor: "Derecha", texto: <IconAlignRight size={16} aria-hidden />, nombre: t("inspector.derecha") },
      ]}
    />
  );
}

export function SelectorFuente({ etiqueta, valor, muestra, onCambio }: { etiqueta: string; valor: string; muestra: string; onCambio: (id: string) => void }) {
  return (
    <div className="flex flex-col gap-1.5">
      <span className="text-texto-2">{etiqueta}</span>
      <div role="radiogroup" aria-label={etiqueta} className="grid grid-cols-4 gap-1.5">
        {FUENTES.map((f) => (
          <button
            key={f.id}
            type="button"
            role="radio"
            aria-checked={f.id === valor}
            aria-label={f.nombre}
            title={f.nombre}
            onClick={() => onCambio(f.id)}
            className="h-9 truncate rounded-control border border-borde bg-campo px-1 text-[16px] text-texto hover:border-texto-3 aria-checked:outline-2 aria-checked:outline-offset-1 aria-checked:outline-acento"
            style={{ fontFamily: `"${f.familia}"` }}
          >
            {muestra}
          </button>
        ))}
      </div>
    </div>
  );
}

function ComoSeMuestra({ capa, onCambio }: { capa: CapaSensor | CapaMedidor; onCambio: (f: FormatoValor) => void }) {
  const t = useT();
  const tipo = useEstado((e) => e.sensores.find((s) => s.id === capa.sensorId)?.tipo ?? "Otro");
  const valor = useEstado((e) => e.valores[capa.sensorId]);
  return (
    <Segmentos
      etiqueta={t("inspector.comoSeMuestra")}
      valor={capa.formato}
      onCambio={onCambio}
      opciones={[
        { valor: "Corto", texto: <span className="cifras text-[14px]">{textoSensor(valor ?? 52.3, tipo, "Corto")}</span> },
        { valor: "Detallado", texto: <span className="cifras text-[14px]">{textoSensor(valor ?? 52.3, tipo, "Detallado")}</span> },
      ]}
    />
  );
}

export function Legibilidad({ capa }: { capa: CapaSensor | CapaTexto | CapaReloj }) {
  const t = useT();
  const medida = useEstado((e) => (e.legibilidad?.capaId === capa.id ? e.legibilidad : null));
  const cambiar = useCambiar(capa);
  return (
    <div className="flex flex-col gap-2 border-t border-borde pt-3">
      <div className="flex items-baseline justify-between">
        <span className="text-texto-2">{t("legibilidad.titulo")}</span>
        {medida && (
          <span className={`cifras text-[14px] ${medida.suficiente ? "text-exito" : "text-aviso"}`}>
            {medida.contraste.toFixed(1).replace(".", ",")} : 1
          </span>
        )}
      </div>
      <p className="text-[12px] leading-snug text-texto-3">
        {!medida ? t("legibilidad.midiendo") : medida.suficiente ? t("legibilidad.bien") : t("legibilidad.mal")}
      </p>
      <Casilla etiqueta={t("legibilidad.velo")} marcada={capa.velo} onCambio={(velo) => cambiar({ velo })} />
    </div>
  );
}

function Seccion({ titulo, children }: { titulo: string; children: React.ReactNode }) {
  return (
    <section className="flex flex-col gap-4 border-t border-borde pt-4" aria-label={titulo}>
      <h3 className="text-[13px] font-semibold text-texto">{titulo}</h3>
      {children}
    </section>
  );
}

export function CamposSensor({ capa }: { capa: CapaSensor }) {
  const t = useT();
  const cambiar = useCambiar(capa);
  return (
    <>
      <BuscadorSensor valor={capa.sensorId} onCambio={(sensorId) => cambiar({ sensorId })} />
      <ComoSeMuestra capa={capa} onCambio={(formato) => cambiar({ formato })} />
      <SelectorFuente etiqueta={t("inspector.fuente")} valor={capa.fuente} muestra="52°" onCambio={(fuente) => cambiar({ fuente })} />
      <Deslizador etiqueta={t("inspector.tamano")} valor={capa.tamano} min={16} max={220} unidad=" px" onCambio={(tamano) => cambiar({ tamano })} />
      <Alinear valor={capa.alineacion} onCambio={(alineacion) => cambiar({ alineacion })} />
      <SelectorColor etiqueta={t("inspector.color")} valor={capa.color} onCambio={(color) => cambiar({ color })} />
      <Seccion titulo={t("inspector.etiqueta")}>
        <CampoTexto etiqueta={t("inspector.textoEtiqueta")} valor={capa.etiqueta} max={60} onCambio={(etiqueta) => cambiar({ etiqueta })} />
        <Segmentos<PosicionEtiqueta>
          etiqueta={t("inspector.posicion")}
          valor={capa.posicionEtiqueta}
          onCambio={(posicionEtiqueta) => cambiar({ posicionEtiqueta })}
          opciones={[
            { valor: "Encima", texto: t("inspector.encima") },
            { valor: "Debajo", texto: t("inspector.debajo") },
            { valor: "Lado", texto: t("inspector.lado") },
          ]}
        />
        <Deslizador etiqueta={t("inspector.tamano")} valor={capa.tamanoEtiqueta} min={10} max={120} unidad=" px" onCambio={(tamanoEtiqueta) => cambiar({ tamanoEtiqueta })} />
        <SelectorFuente etiqueta={t("inspector.fuente")} valor={capa.fuenteEtiqueta} muestra="CPU" onCambio={(fuenteEtiqueta) => cambiar({ fuenteEtiqueta })} />
        <SelectorColor etiqueta={t("inspector.colorEtiqueta")} valor={capa.colorEtiqueta} onCambio={(colorEtiqueta) => cambiar({ colorEtiqueta })} />
      </Seccion>
      <Legibilidad capa={capa} />
    </>
  );
}

export function CamposTexto({ capa }: { capa: CapaTexto }) {
  const t = useT();
  const cambiar = useCambiar(capa);
  return (
    <>
      <CampoTexto etiqueta={t("inspector.texto")} valor={capa.texto} onCambio={(texto) => cambiar({ texto })} />
      <SelectorFuente etiqueta={t("inspector.fuente")} valor={capa.fuente} muestra="Aa" onCambio={(fuente) => cambiar({ fuente })} />
      <Deslizador etiqueta={t("inspector.tamano")} valor={capa.tamano} min={10} max={200} unidad=" px" onCambio={(tamano) => cambiar({ tamano })} />
      <Alinear valor={capa.alineacion} onCambio={(alineacion) => cambiar({ alineacion })} />
      <SelectorColor etiqueta={t("inspector.color")} valor={capa.color} onCambio={(color) => cambiar({ color })} />
      <Legibilidad capa={capa} />
    </>
  );
}

export function CamposReloj({ capa }: { capa: CapaReloj }) {
  const t = useT();
  const cambiar = useCambiar(capa);
  return (
    <>
      <Segmentos<FormatoReloj>
        etiqueta={t("reloj.formato")}
        valor={capa.formato}
        onCambio={(formato) => cambiar({ formato })}
        opciones={[
          { valor: "Hora12", texto: t("reloj.12h") },
          { valor: "Hora24", texto: t("reloj.24h") },
        ]}
      />
      <Casilla etiqueta={t("reloj.segundos")} marcada={capa.mostrarSegundos} onCambio={(mostrarSegundos) => cambiar({ mostrarSegundos })} />
      <Casilla etiqueta={t("reloj.fecha")} marcada={capa.mostrarFecha} onCambio={(mostrarFecha) => cambiar({ mostrarFecha })} />
      <SelectorFuente etiqueta={t("inspector.fuente")} valor={capa.fuente} muestra="12:34" onCambio={(fuente) => cambiar({ fuente })} />
      <Deslizador etiqueta={t("inspector.tamano")} valor={capa.tamano} min={14} max={220} unidad=" px" onCambio={(tamano) => cambiar({ tamano })} />
      <Alinear valor={capa.alineacion} onCambio={(alineacion) => cambiar({ alineacion })} />
      <SelectorColor etiqueta={t("inspector.color")} valor={capa.color} onCambio={(color) => cambiar({ color })} />
      <Legibilidad capa={capa} />
    </>
  );
}

export function CamposMedidor({ capa }: { capa: CapaMedidor }) {
  const t = useT();
  const cambiar = useCambiar(capa);
  return (
    <>
      <BuscadorSensor valor={capa.sensorId} onCambio={(sensorId) => cambiar({ sensorId })} />
      <Segmentos
        etiqueta={t("inspector.forma")}
        valor={capa.estilo}
        onCambio={(estilo) => cambiar({ estilo })}
        opciones={[{ valor: "Anillo", texto: t("inspector.anillo") }, { valor: "Barra", texto: t("inspector.barra") }]}
      />
      <Campo etiqueta={t("inspector.escala")}>
        <div className="flex gap-2">
          <CampoNumero etiqueta={t("inspector.desde")} valor={capa.minimo} onCambio={(minimo) => cambiar({ minimo })} />
          <CampoNumero etiqueta={t("inspector.hasta")} valor={capa.maximo} onCambio={(maximo) => cambiar({ maximo })} />
        </div>
      </Campo>
      <Deslizador etiqueta={t(capa.estilo === "Anillo" ? "inspector.diametro" : "inspector.largo")} valor={capa.ancho} min={40} max={600} unidad=" px" onCambio={(ancho) => cambiar({ ancho })} />
      <Deslizador etiqueta={t("inspector.grosor")} valor={capa.grosor} min={2} max={60} unidad=" px" onCambio={(grosor) => cambiar({ grosor })} />
      <SelectorColor etiqueta={t("inspector.color")} valor={capa.color} onCambio={(color) => cambiar({ color })} />
      <Casilla etiqueta={t("inspector.mostrarCifra")} marcada={capa.mostrarValor} onCambio={(mostrarValor) => cambiar({ mostrarValor })} />
      {capa.mostrarValor && (
        <>
          <ComoSeMuestra capa={capa} onCambio={(formato) => cambiar({ formato })} />
          <SelectorFuente etiqueta={t("inspector.fuente")} valor={capa.fuente} muestra="38%" onCambio={(fuente) => cambiar({ fuente })} />
        </>
      )}
    </>
  );
}

const ESTILOS_ESFERA: EstiloFondoReloj[] = ["Cronografo", "Orbital", "Radar", "Minimal", "Matriz"];

export function CamposEsfera({ capa }: { capa: CapaEsfera }) {
  const t = useT();
  const cambiar = useCambiar(capa);
  const temaAncho = useEstado((e) => e.tema?.ancho ?? 640);
  const temaAlto = useEstado((e) => e.tema?.alto ?? 480);
  const maxTamano = Math.max(temaAncho, temaAlto);

  return (
    <>
      <div className="flex flex-col gap-1.5">
        <span className="text-texto-2">{t("esfera.estilo")}</span>
        <div role="radiogroup" aria-label={t("esfera.estilo")} className="grid grid-cols-2 gap-1.5">
          {ESTILOS_ESFERA.map((est) => (
            <button
              key={est}
              type="button"
              role="radio"
              aria-checked={capa.estilo === est}
              onClick={() => cambiar({ estilo: est })}
              className="h-8 rounded-control border border-borde px-2 text-[12px] text-texto-2 hover:text-texto aria-checked:border-borde-fuerte aria-checked:bg-realce aria-checked:text-texto"
            >
              {t(`esfera.estilo.${est}`)}
            </button>
          ))}
        </div>
      </div>
      <Deslizador etiqueta={t("inspector.tamano")} valor={capa.tamano} min={64} max={maxTamano} paso={2} unidad=" px" onCambio={(tamano) => cambiar({ tamano })} />
      <button
        type="button"
        onClick={() => cambiar({ x: Math.round((temaAncho - capa.tamano) / 2), y: Math.round((temaAlto - capa.tamano) / 2) })}
        className="h-8 rounded-control border border-borde px-2 text-[12px] text-texto-2 hover:border-borde-fuerte hover:bg-realce hover:text-texto"
      >
        {t("esfera.centrar")}
      </button>
      <Segmentos<string>
        etiqueta={t("esfera.rotacion")}
        valor={String(capa.rotacion)}
        onCambio={(v) => cambiar({ rotacion: Number(v) })}
        opciones={[
          { valor: "0", texto: "0°" },
          { valor: "90", texto: "90°" },
          { valor: "180", texto: "180°" },
          { valor: "270", texto: "270°" },
        ]}
      />
      <Seccion titulo={t("esfera.colores")}>
        <SelectorColor etiqueta={t("esfera.colorAcento")} valor={capa.colorAcento} onCambio={(colorAcento) => cambiar({ colorAcento })} />
        <SelectorColor etiqueta={t("esfera.colorHora")} valor={capa.colorHora} onCambio={(colorHora) => cambiar({ colorHora })} />
        <SelectorColor etiqueta={t("esfera.colorMinuto")} valor={capa.colorMinuto} onCambio={(colorMinuto) => cambiar({ colorMinuto })} />
        <SelectorColor etiqueta={t("esfera.colorMarcas")} valor={capa.colorMarcas} onCambio={(colorMarcas) => cambiar({ colorMarcas })} />
      </Seccion>
      <Seccion titulo={t("esfera.fondo")}>
        <Deslizador etiqueta={t("esfera.opacidadFondo")} valor={capa.opacidadFondo} min={0} max={100} paso={5} unidad=" %" onCambio={(opacidadFondo) => cambiar({ opacidadFondo })} />
        {capa.opacidadFondo > 0 && (
          <>
            <SelectorColor etiqueta={t("esfera.colorFondo")} valor={capa.colorFondo} onCambio={(colorFondo) => cambiar({ colorFondo })} />
            <button
              type="button"
              onClick={() => cambiar({ opacidadFondo: 0 })}
              className="h-8 rounded-control border border-borde px-2 text-[12px] text-texto-2 hover:border-borde-fuerte hover:text-texto"
            >
              {t("esfera.transparente")}
            </button>
          </>
        )}
      </Seccion>
    </>
  );
}

export function CamposEspejo({ capa }: { capa: CapaEspejo }) {
  const t = useT();
  const cambiar = useCambiar(capa);
  const temaAncho = useEstado((e) => e.tema?.ancho ?? 640);
  const temaAlto = useEstado((e) => e.tema?.alto ?? 480);
  const monitores = useEstado((e) => e.monitores);

  const opcionesMonitor = monitores.length > 0
    ? monitores.map((m) => ({
        valor: String(m.indice),
        texto: `${t("espejo.monitorNombre", { n: m.indice + 1, ancho: m.ancho, alto: m.alto })}${m.principal ? ` (${t("espejo.principal")})` : ""}`,
      }))
    : [{ valor: "0", texto: `${t("espejo.monitor")} 1` }];

  return (
    <>
      <Selector
        etiqueta={t("espejo.monitor")}
        valor={String(capa.monitor)}
        grupos={[{ titulo: t("espejo.monitor"), opciones: opcionesMonitor }]}
        onCambio={(v) => cambiar({ monitor: Number(v) })}
      />
      <div className="grid grid-cols-2 gap-1.5">
        <button
          type="button"
          onClick={() => cambiar({ x: 0, y: 0, ancho: temaAncho, alto: temaAlto, radio: 0 })}
          className="h-8 rounded-control border border-borde px-2 text-[12px] text-texto-2 hover:border-borde-fuerte hover:bg-realce hover:text-texto"
        >
          {t("espejo.llenarPantalla")}
        </button>
        <button
          type="button"
          onClick={() => cambiar({ x: Math.round(temaAncho * 0.04), y: Math.round(temaAlto * 0.04), ancho: Math.round(temaAncho * 0.5), alto: Math.round(temaAlto * 0.5), radio: 14 })}
          className="h-8 rounded-control border border-borde px-2 text-[12px] text-texto-2 hover:border-borde-fuerte hover:bg-realce hover:text-texto"
        >
          {t("espejo.pip")}
        </button>
      </div>
      <Segmentos<AjusteFondo>
        etiqueta={t("fondo.ajuste")}
        valor={capa.ajuste}
        onCambio={(ajuste) => cambiar({ ajuste })}
        opciones={[
          { valor: "Cubrir", texto: t("fondo.llenar") },
          { valor: "Contener", texto: t("fondo.entero") },
          { valor: "Estirar", texto: t("fondo.estirar") },
        ]}
      />
      <Deslizador etiqueta={t("espejo.fps")} valor={capa.fps} min={1} max={30} unidad=" fps" onCambio={(fps) => cambiar({ fps })} />
      <Deslizador etiqueta={t("espejo.ancho")} valor={capa.ancho} min={64} max={temaAncho} unidad=" px" onCambio={(ancho) => cambiar({ ancho })} />
      <Deslizador etiqueta={t("espejo.alto")} valor={capa.alto} min={48} max={temaAlto} unidad=" px" onCambio={(alto) => cambiar({ alto })} />
      <Deslizador etiqueta={t("espejo.esquinas")} valor={capa.radio} min={0} max={60} unidad=" px" onCambio={(radio) => cambiar({ radio })} />
      <Seccion titulo={t("espejo.recortar")}>
        <Casilla etiqueta={t("espejo.recortar")} marcada={capa.recortar} onCambio={(recortar) => cambiar({ recortar })} />
        {capa.recortar && (
          <>
            <Deslizador
              etiqueta={t("espejo.recorteX")}
              valor={capa.recorteX}
              min={0}
              max={95}
              unidad=" %"
              onCambio={(recorteX) => cambiar({ recorteX, recorteAncho: Math.min(capa.recorteAncho, 100 - recorteX) })}
            />
            <Deslizador
              etiqueta={t("espejo.recorteY")}
              valor={capa.recorteY}
              min={0}
              max={95}
              unidad=" %"
              onCambio={(recorteY) => cambiar({ recorteY, recorteAlto: Math.min(capa.recorteAlto, 100 - recorteY) })}
            />
            <Deslizador
              etiqueta={t("espejo.recorteAncho")}
              valor={capa.recorteAncho}
              min={5}
              max={Math.max(5, 100 - capa.recorteX)}
              unidad=" %"
              onCambio={(recorteAncho) => cambiar({ recorteAncho })}
            />
            <Deslizador
              etiqueta={t("espejo.recorteAlto")}
              valor={capa.recorteAlto}
              min={5}
              max={Math.max(5, 100 - capa.recorteY)}
              unidad=" %"
              onCambio={(recorteAlto) => cambiar({ recorteAlto })}
            />
            <button
              type="button"
              onClick={() => cambiar({ recorteX: 0, recorteY: 0, recorteAncho: 100, recorteAlto: 100 })}
              className="h-8 rounded-control border border-borde px-2 text-[12px] text-texto-2 hover:border-borde-fuerte hover:text-texto"
            >
              {t("espejo.restablecerRecorte")}
            </button>
          </>
        )}
      </Seccion>
    </>
  );
}
