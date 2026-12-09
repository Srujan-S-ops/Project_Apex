package com.apex.engine.ai;

/** AI difficulty: scales tactical eagerness (pace scaling itself happens in Unity's AIProfile). */
// JAVA CONCEPT: ENUM: fixed set of constants, each with its own field values
public enum Difficulty {
    EASY(0.7, -0.01), MEDIUM(1.0, 0.0), HARD(1.15, 0.006);

    private final double windowFactor;
    private final double speedOffset;

    // JAVA CONCEPT: ENUM CONSTRUCTOR: implicitly private, runs once per constant
    Difficulty(double windowFactor, double speedOffset) {
        this.windowFactor = windowFactor;
        this.speedOffset = speedOffset;
    }

    public double windowFactor() {
        return windowFactor;
    }

    public double speedOffset() {
        return speedOffset;
    }

    // JAVA CONCEPT: STATIC METHOD + EXCEPTION HANDLING: valueOf() throws IllegalArgumentException, caught to return a default
    public static Difficulty parse(String s) {
        if (s == null) {
            return MEDIUM;
        }
        try {
            return valueOf(s.trim().toUpperCase());
        } catch (IllegalArgumentException e) {
            return MEDIUM;
        }
    }
}
