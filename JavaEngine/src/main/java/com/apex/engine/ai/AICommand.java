package com.apex.engine.ai;

import com.apex.engine.net.dto.Dtos;

/** Decision for one driver. */
// JAVA CONCEPT: RECORD (Java 16+): immutable data class - constructor, getters, equals/hashCode/toString auto-generated
public record AICommand(int driverId, TacticalMode mode, double speedScale, double lateralTarget, double aggression) {

    // JAVA CONCEPT: STATIC FACTORY METHOD: creates a ready-made object without calling 'new' outside
    public static AICommand neutral(int driverId) {
        return new AICommand(driverId, TacticalMode.RACE, 1.0, 0.0, 0.5);
    }

    public Dtos.AICommandDto toDto() {
        return new Dtos.AICommandDto(driverId, mode.name(), (float) speedScale, (float) lateralTarget, (float) aggression);
    }
}
