package com.apex.engine.error;

/** Root of the engine's exception hierarchy; carries a stable error code sent to clients. */
// JAVA CONCEPT: CUSTOM EXCEPTION + INHERITANCE: extends RuntimeException (unchecked); root of our exception hierarchy
public class ApexException extends RuntimeException {
    private final String code;

    // JAVA CONCEPT: CONSTRUCTOR OVERLOADING: two constructors with different parameters; super(...) calls the parent constructor
    public ApexException(String code, String message) {
        super(message);
        this.code = code;
    }

    public ApexException(String code, String message, Throwable cause) {
        super(message, cause);
        this.code = code;
    }

    public String getCode() {
        return code;
    }
}
