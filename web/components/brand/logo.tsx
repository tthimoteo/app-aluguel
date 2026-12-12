import Image from "next/image";
import { cn } from "@/lib/utils";

type LogoProps = {
  className?: string;
  compact?: boolean;
  /**
   * `light` — fundo claro (header/login): L laranja + UNNO navy.
   * `dark` — fundo escuro (sidebar): badge preto.
   * `orange` — fundo azul/escuro (hero): wordmark laranja sem caixa.
   */
  surface?: "light" | "dark" | "orange";
};

export function Logo({ className, compact = false, surface = "light" }: LogoProps) {
  const src =
    surface === "dark"
      ? "/lunno-logo-badge.png"
      : surface === "orange"
        ? "/lunno-logo-orange.png"
        : "/lunno-logo.png";
  const width = compact ? 112 : surface === "orange" ? 200 : 152;
  const height = compact ? 28 : surface === "orange" ? 52 : 38;

  return (
    <div className={cn("flex items-center", className)}>
      <Image
        src={src}
        alt="Lunno"
        width={width}
        height={height}
        className={cn(
          "h-auto w-auto object-contain",
          compact ? "max-h-7" : surface === "orange" ? "max-h-12" : "max-h-9",
          surface === "dark" && "rounded-[4px]",
        )}
        priority
      />
    </div>
  );
}
