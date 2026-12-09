package com.apex.engine.config;

import com.apex.engine.net.ApexWebSocketHandler;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.web.socket.config.annotation.EnableWebSocket;
import org.springframework.web.socket.config.annotation.WebSocketConfigurer;
import org.springframework.web.socket.config.annotation.WebSocketHandlerRegistry;
import org.springframework.web.socket.server.standard.ServletServerContainerFactoryBean;

/** Registers the /apex endpoint and sizes buffers for track geometry payloads. */
@Configuration
@EnableWebSocket
// JAVA CONCEPT: INTERFACE IMPLEMENTATION: implements Spring's WebSocketConfigurer interface
public class WebSocketConfig implements WebSocketConfigurer {
    private final ApexWebSocketHandler handler;

    public WebSocketConfig(ApexWebSocketHandler handler) {
        this.handler = handler;
    }

    // JAVA CONCEPT: METHOD OVERRIDING: implementing the interface's method
    @Override
    public void registerWebSocketHandlers(WebSocketHandlerRegistry registry) {
        registry.addHandler(handler, "/apex").setAllowedOrigins("*");
    }

    @Bean
    public ServletServerContainerFactoryBean createWebSocketContainer() {
        ServletServerContainerFactoryBean c = new ServletServerContainerFactoryBean();
        c.setMaxTextMessageBufferSize(4 * 1024 * 1024);
        c.setMaxBinaryMessageBufferSize(1024 * 1024);
        c.setMaxSessionIdleTimeout(60_000L);
        return c;
    }
}
