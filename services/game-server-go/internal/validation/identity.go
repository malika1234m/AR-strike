package validation

import (
	"github.com/golang-jwt/jwt/v5"
	"github.com/google/uuid"
	"time"
)

type Identity struct {
	jwt.RegisteredClaims
	Name string `json:"name"`
	Role string `json:"role"`
}

func Verify(raw string, key []byte) (*Identity, bool) {
	var claims Identity
	_, err := jwt.ParseWithClaims(raw, &claims, func(t *jwt.Token) (any, error) { return key, nil },
		jwt.WithValidMethods([]string{"HS256"}), jwt.WithIssuer("ar-strike"), jwt.WithAudience("arena"), jwt.WithExpirationRequired(), jwt.WithLeeway(2*time.Second))
	return &claims, err == nil && uuid.Validate(claims.Subject) == nil && claims.Name != ""
}
