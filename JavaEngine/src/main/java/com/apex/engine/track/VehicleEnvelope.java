package com.apex.engine.track;

/** Performance limits used to turn curvature into target speeds. */
// JAVA CONCEPT: RECORD with validation
public record VehicleEnvelope(double mu, double massKg, double downforceCoef, double maxAccel, double maxBrake, double topSpeed) {

    // JAVA CONCEPT: COMPACT CONSTRUCTOR: throws IllegalArgumentException for invalid values
    public VehicleEnvelope {
        if (mu <= 0 || massKg <= 0 || maxAccel <= 0 || maxBrake <= 0 || topSpeed <= 0 || downforceCoef < 0) {
            throw new IllegalArgumentException("vehicle envelope values must be positive");
        }
    }

    // JAVA CONCEPT: STATIC FACTORY METHOD: default GT3 car object
    public static VehicleEnvelope gt3() {
        return new VehicleEnvelope(1.35, 1300, 0.5 * 1.225 * 3.1, 7.5, 13.5, 78);
    }
}
