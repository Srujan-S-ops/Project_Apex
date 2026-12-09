package com.apex.engine.error;

/** Malformed, unknown or semantically invalid client message. */
// JAVA CONCEPT: INHERITANCE: custom exception extends ApexException
public class ProtocolException extends ApexException {
    // JAVA CONCEPT: CONSTRUCTOR OVERLOADING: with and without a cause
    public ProtocolException(String message) {
        super("PROTOCOL", message);
    }

    public ProtocolException(String message, Throwable cause) {
        super("PROTOCOL", message, cause);
    }
}
