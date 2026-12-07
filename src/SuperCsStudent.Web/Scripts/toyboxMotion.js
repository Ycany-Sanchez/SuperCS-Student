import gsap from "gsap";

const mountedRoots = new WeakMap();

function prefersReducedMotion() {
  return (
    typeof window !== "undefined" &&
    window.matchMedia &&
    window.matchMedia("(prefers-reduced-motion: reduce)").matches
  );
}

function hasFinePointer() {
  return (
    typeof window !== "undefined" &&
    window.matchMedia &&
    window.matchMedia("(pointer: fine)").matches
  );
}

export function mountHomeToybox(root) {
  if (!root || typeof window === "undefined") return;
  disposeHomeToybox(root);

  if (prefersReducedMotion()) {
    return;
  }

  const cleanups = [];
  const ctx = gsap.context(() => {
    const heroLines = root.querySelectorAll("[data-toy-hero]");
    if (heroLines.length) {
      gsap.from(heroLines, {
        y: 26,
        opacity: 0,
        duration: 0.72,
        stagger: 0.08,
        ease: "expo.out",
        clearProps: "transform,opacity"
      });
    }

    const toyPieces = root.querySelectorAll("[data-toy-piece]");
    if (toyPieces.length) {
      gsap.from(toyPieces, {
        y: 22,
        scale: 0.94,
        opacity: 0,
        duration: 0.68,
        stagger: 0.09,
        delay: 0.12,
        ease: "back.out(1.65)",
        clearProps: "transform,opacity"
      });
    }

    const studioTiles = root.querySelectorAll("[data-toy-tile]");
    if (studioTiles.length) {
      gsap.from(studioTiles, {
        y: 20,
        opacity: 0,
        duration: 0.62,
        stagger: 0.07,
        delay: 0.22,
        ease: "expo.out",
        clearProps: "transform,opacity"
      });
    }

    const footerTiles = root.querySelectorAll("[data-toy-footer]");
    if (footerTiles.length) {
      gsap.from(footerTiles, {
        y: 18,
        scale: 0.96,
        opacity: 0,
        duration: 0.56,
        stagger: 0.06,
        delay: 0.34,
        ease: "back.out(1.5)",
        clearProps: "transform,opacity"
      });
    }
  }, root);

  // Subtle pointer-reactive magnetic micro-shift on desktop fine pointers only
  if (hasFinePointer()) {
    const pieces = root.querySelectorAll("[data-toy-piece]");
    pieces.forEach((piece) => {
      const visual = piece.querySelector("[data-toy-visual]");
      if (!visual) return;

      const onMove = (e) => {
        const rect = piece.getBoundingClientRect();
        const relX = (e.clientX - rect.left) / rect.width - 0.5;
        const relY = (e.clientY - rect.top) / rect.height - 0.5;
        gsap.to(visual, {
          x: relX * 10,
          y: relY * 8,
          duration: 0.35,
          ease: "power2.out",
          overwrite: "auto"
        });
      };

      const onLeave = () => {
        gsap.to(visual, {
          x: 0,
          y: 0,
          duration: 0.55,
          ease: "elastic.out(1, 0.55)",
          overwrite: "auto"
        });
      };

      piece.addEventListener("pointermove", onMove);
      piece.addEventListener("pointerleave", onLeave);
      cleanups.push(() => {
        piece.removeEventListener("pointermove", onMove);
        piece.removeEventListener("pointerleave", onLeave);
      });
    });
  }

  mountedRoots.set(root, { ctx, cleanups });
}

export function pulseToyTile(root, pieceId) {
  if (!root || prefersReducedMotion()) return;
  const target = root.querySelector(`[data-toy-piece="${pieceId}"] [data-toy-visual]`);
  if (!target) return;

  gsap.fromTo(
    target,
    { scale: 0.9, rotate: -2 },
    {
      scale: 1,
      rotate: 0,
      duration: 0.46,
      ease: "back.out(2.1)",
      overwrite: "auto",
      clearProps: "transform"
    }
  );
}

export function disposeHomeToybox(root) {
  if (!root) return;
  const entry = mountedRoots.get(root);
  if (!entry) return;
  entry.cleanups.forEach((fn) => fn());
  entry.ctx.revert();
  mountedRoots.delete(root);
}
