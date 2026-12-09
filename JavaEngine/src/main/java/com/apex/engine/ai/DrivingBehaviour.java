package com.apex.engine.ai;

/** Strategy interface for anything able to make a tactical decision. */
// JAVA CONCEPT: INTERFACE: a contract (decide, name) implemented by DriverPersonality - enables polymorphism (Strategy pattern)
public interface DrivingBehaviour {
    AICommand decide(DecisionContext context);

    String name();
}
