`timescale 1ns/1ps
module hdlgen_viterbi_demo (input wire clk, input wire rst, input wire in_valid,
    input wire in_bit, output reg out_valid, output reg [1:0] code_out);
    reg [1:0] state;
    always @(posedge clk) begin
        if (rst) begin state <= 0; out_valid <= 0; code_out <= 0; end
        else begin out_valid <= in_valid; if (in_valid) begin case (state)
            2'd0: begin state <= in_bit ? 2'd2 : 2'd0; code_out <= in_bit ? 2'd3 : 2'd0; end
            2'd1: begin state <= in_bit ? 2'd2 : 2'd0; code_out <= in_bit ? 2'd0 : 2'd3; end
            2'd2: begin state <= in_bit ? 2'd3 : 2'd1; code_out <= in_bit ? 2'd2 : 2'd1; end
            2'd3: begin state <= in_bit ? 2'd3 : 2'd1; code_out <= in_bit ? 2'd1 : 2'd2; end
            default: begin state <= 0; code_out <= 0; end
        endcase end end
    end
endmodule
