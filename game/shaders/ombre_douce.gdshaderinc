// L'ombre douce du moteur est tramée, et l'agrandissement de l'image souligne cette trame. On fait la moyenne avec les trois voisins du même carré de 2 x 2 pixels : quatre fois plus d'échantillons, presque sans coût.
float calm(float a, vec2 px) { vec2 s = 1.0 - 2.0 * mod(floor(px), 2.0); a += 0.5 * s.x * dFdxFine(a); return clamp(a + 0.5 * s.y * dFdyFine(a), 0.0, 1.0); }
