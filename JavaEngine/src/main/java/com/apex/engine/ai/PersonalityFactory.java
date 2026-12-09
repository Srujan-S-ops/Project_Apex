package com.apex.engine.ai;

/** Creates personalities from the client's personality names. */
// JAVA CONCEPT: FACTORY DESIGN PATTERN: private constructor (no objects); static method creates the right subclass
public final class PersonalityFactory {
    private PersonalityFactory() {
    }

    // JAVA CONCEPT: POLYMORPHISM (UPCASTING): return type is parent DriverPersonality, actual object is a subclass
    public static DriverPersonality create(String name, Difficulty difficulty) {
        if (name == null) {
            return new BalancedPersonality(difficulty);
        }
        // JAVA CONCEPT: SWITCH EXPRESSION (Java 14+) with arrow syntax
        return switch (name.trim().toLowerCase()) {
            case "aggressive" -> new AggressivePersonality(difficulty);
            case "defensive" -> new DefensivePersonality(difficulty);
            default -> new BalancedPersonality(difficulty);
        };
    }
}
